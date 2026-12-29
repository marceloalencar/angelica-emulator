// AngelEmu - Perfect World Server Emulator
// Copyright (C) 2018  Marcelo Alencar
//
// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, version 3 of the License.
//
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License
// along with this program.  If not, see <https://www.gnu.org/licenses/>.
using AngelEmu.Persistence;
using AngelEmu.Protocol;
using AngelEmu.Protocol.Packets;
using Microsoft.Extensions.Logging;

namespace AngelEmu.Network;

/// <summary>Letters between characters, with items and money.</summary>
internal sealed partial class ClientSession
{
    // The one that the client shows and charges.
    private const int Postage = 500;
    private const int MaxTitleLength = 40;
    private const int MaxLetterLength = 1000;

    /// <returns>False when it is not one of these packets.</returns>
    private bool TryHandleMail(RawPacket packet)
    {
        int id = _character!.Id;
        switch (packet.Id)
        {
            case PacketId.CheckNewMail:
                if (characters.ListMail(id).Exists(m => !m.IsRead))
                    Post(new NewMailAnnounce(id));
                return true;

            case PacketId.GetMailList:
                // TODO: remove the old ones, since the client shows how many days they have.
                Post(new MailListReply(id, [.. characters.ListMail(id).Select(DescribeMail)]));
                return true;

            case PacketId.GetMail:
                ShowMail(MailRequest.Parse(packet.Body).Number);
                return true;

            case PacketId.TakeMailContent:
                MailRequest wanted = MailRequest.Parse(packet.Body);
                lock (_stateLock)
                    TakeFromMail(wanted.Number, (MailContent)wanted.Value);
                return true;

            case PacketId.DeleteMail:
                byte deleted = MailRequest.Parse(packet.Body).Number;
                bool found = characters.FindMail(id, deleted) is Mail old && characters.Delete(old);
                Post(new DeleteMailReply(found ? MailResult.Success : MailResult.Failed, id, deleted));
                return true;

            case PacketId.KeepMail:
                (byte kept, byte isKept) = MailRequest.Parse(packet.Body);
                Mail? mail = characters.FindMail(id, kept);
                if (mail != null)
                {
                    mail.IsKept = isKept != 0;
                    characters.Update(mail);
                }
                Post(new KeepMailReply(mail != null ? MailResult.Success : MailResult.Failed, id, kept, isKept != 0));
                return true;

            case PacketId.SendMail:
                SendMailRequest letter = SendMailRequest.Parse(packet.Body);
                lock (_stateLock)
                    Post(new SendMailReply(SendMail(letter), id, letter));
                return true;

            default:
                return false;
        }
    }

    private static MailHeader DescribeMail(Mail mail)
    {
        MailContent content = (mail.IsRead ? MailContent.None : MailContent.Unread) | (mail.ItemTemplate != 0 ? MailContent.Item : MailContent.None)
            | (mail.Money > 0 ? MailContent.Money : MailContent.None) | (mail.IsKept ? MailContent.Kept : MailContent.None);
        return new MailHeader(mail.Number, mail.From, mail.FromName, mail.To, mail.Title, mail.SentAt, content);
    }

    private void ShowMail(byte number)
    {
        int id = _character!.Id;
        if (characters.FindMail(id, number) is not Mail mail)
        {
            logger.LogInformation("Character {Id} has no mail {Number}", id, number);
            return;
        }
        MailHeader header = DescribeMail(mail);
        if (!mail.IsRead)
        {
            mail.IsRead = true;
            characters.Update(mail);
        }
        TradedItem item = mail.ItemTemplate == 0 ? TradedItem.None : DescribeItem(mail);
        Post(new MailReply(id, header, mail.Text, item, mail.Money));
    }

    private static TradedItem DescribeItem(Mail mail) => new(0, mail.ItemTemplate, mail.ItemCount, mail.ItemData ?? []) { Expires = mail.ItemExpires };

    private void TakeFromMail(byte number, MailContent wanted)
    {
        Character character = _character!;
        if (characters.FindMail(character.Id, number) is not Mail mail)
        {
            Post(new MailContentReply(MailResult.Failed, number, 0, 0));
            return;
        }
        List<GameData> changes = [];
        if (wanted.HasFlag(MailContent.Item) && mail.ItemTemplate != 0)
        {
            if (_inventory!.PrepareExchange([], [DescribeItem(mail)]) is Inventory.Exchanged taken)
            {
                _inventory.Apply(taken);
                changes.AddRange(taken.Received);
                (mail.ItemTemplate, mail.ItemCount, mail.ItemData, mail.ItemExpires) = (0, 0, null, 0);
            }
            else
            {
                Refuse(RefusalReason.BagIsFull);
            }
        }
        if (wanted.HasFlag(MailContent.Money) && mail.Money > 0 && character.Money + (long)mail.Money <= MoneyData.Limit)
        {
            ChangeMoney(mail.Money);
            mail.Money = 0;
            changes.Add(new MoneyData(character.Money));
        }
        if (changes.Count > 0)
        {
            characters.Update(character, mail);
            Post(new GameDataPacket([.. changes]));
        }
        Post(new MailContentReply(MailResult.Success, number, mail.Money, mail.ItemCount));
    }

    private MailResult SendMail(SendMailRequest letter)
    {
        Character character = _character!;
        long cost = Postage + (long)letter.Money;
        if (letter.ToId == character.Id)
            return MailResult.ToItself;
        if (characters.Find(letter.ToId) is not Character target || letter.Title.Length > MaxTitleLength || letter.Text.Length > MaxLetterLength
            || letter.Money < 0 || cost > character.Money)
            return MailResult.Failed;
        if (target.DeletedAt != null)
            return MailResult.MailboxIsFrozen;
        if (characters.FindFreeMailNumber(target.Id) is not byte number)
            return MailResult.MailboxIsFull;

        BagItem? item = letter.Template == 0 ? null : _inventory!.Find(Bag.Inventory, letter.Slot);
        if (letter.Template != 0 && (item?.Template != letter.Template || item.Count < letter.Count || letter.Count <= 0
            || world.IsOffered(character.Id, this, letter.Slot) || catalog.FindItem(letter.Template)?.Flags.HasFlag(ItemFlags.CannotTrade) != false))
            return MailResult.WrongAttachment;

        if (item != null)
            _inventory!.TryRemove(Bag.Inventory, letter.Slot, letter.Count);
        ChangeMoney((int)-cost);
        characters.Update(character, new Mail
        {
            To = target.Id,
            Number = number,
            From = character.Id,
            FromName = character.Name,
            Title = letter.Title,
            Text = letter.Text,
            SentAt = DateTime.UtcNow,
            ItemTemplate = item?.Template ?? 0,
            ItemCount = item == null ? 0 : letter.Count,
            ItemData = item?.Data,
            ItemExpires = item?.Expires ?? 0,
            Money = letter.Money
        });
        if (item != null)
            Post(new GameDataPacket(new ItemLostData(Bag.Inventory, (byte)letter.Slot, letter.Count, letter.Template, ItemLostReason.Dropped)));
        Post(new GameDataPacket(new MoneyData(character.Money)));
        world.TrySend(target.Id, new NewMailAnnounce(target.Id));
        return MailResult.Success;
    }
}
