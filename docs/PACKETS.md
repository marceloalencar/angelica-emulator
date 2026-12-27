# Packets

Every packet type found in the 1.8.7 client (`element/x64/elementclient_64.exe`),
and which of them AngelEmu implements.

| Kind | In the client | Implemented |
|---|---|---|
| [Packets](#packets-1) | 651 | 77 |
| [Game messages from the server](#game-messages-from-the-server) | 636 | 211 |
| [Game messages from the client](#game-messages-from-the-client) | 319 | 63 |

"Implemented" means that AngelEmu can read or write it, not that the feature is
complete. In the tables:

- An empty **AngelEmu** column means not implemented.
- **Always empty**: AngelEmu only answers that there is nothing, such as no mail.
- **No answer**: the official server did not answer it in the recorded sessions, so
  neither does AngelEmu.
- **Not confirmed**: written, but not tried with the real client.
- **Not used yet**: AngelEmu can already write or read it, with the same bytes as the
  recorded ones, but the feature that needs it does not exist.
- **Recorded**: seen in sessions recorded on an official server. The ones that
  are recorded but not implemented are good candidates to do next. Now only
  `ACRemoteCode` is left, on purpose.

## Packets

The outer layer: a number, a length and a body. The names are the client's own
class names. `_Re` is the reply to the packet with the same name.

**Accepted in** tells when the client accepts the packet from the server: during
the login, in the character list or in the world. At any other time the client
disconnects. Empty means that it never accepts it: the client only sends it, or
does not use it.

An asterisk (*) marks a name deduced from the packet's position, right after its
request, or from its use. `?` means that the name was not found.

AngelEmu has no use for the anti-cheat. It ignores `ACReport`, and on purpose it
never sends `ACRemoteCode`, which has a program for the client to run, or `ACQuestion`.

| Id | Name | Accepted in | Recorded from | AngelEmu |
|---|---|---|---|---|
| 0x00 | (no name) game messages | characters, world | server | **Sends** |
| 0x01 | `Challenge` | login | server | **Sends** |
| 0x02 | `KeyExchange` | login | both | **Receives and sends** |
| 0x03 | `Response` |  | client | **Receives** |
| 0x04 | `OnlineAnnounce` | login | server | **Sends** |
| 0x05 | `ErrorInfo` | login, characters, world |  | **Sends** |
| 0x06 | `StatusAnnounce` | world |  |  |
| 0x07 | `RoleStatusAnnounce` | world |  |  |
| 0x10 | `CompressBinder` | characters, world |  |  |
| 0x22 | `GamedataSend` | characters, world | client | **Receives** |
| 0x24 | `UpdateRemainTime` | login, characters, world |  |  |
| 0x25 | `CollectClientMachineInfo` |  |  |  |
| 0x45 | `PlayerLogout` | world | server | **Sends** |
| 0x46 | `SelectRole` |  | client | **Receives** |
| 0x47 | `SelectRole_Re` | characters | server | **Sends** |
| 0x48 | `EnterWorld` |  | client | **Receives** |
| 0x4F | `PublicChat` |  |  | **Receives** |
| 0x50 | `ChatMessage` | characters, world | server | **Sends** |
| 0x52 | `RoleList` |  | client | **Receives** |
| 0x53 | `RoleList_Re` | characters | server | **Sends** |
| 0x54 | `CreateRole` * |  | client | **Receives** |
| 0x55 | `CreateRole_Re` * | characters | server | **Sends** |
| 0x56 | `DeleteRole` |  |  | **Receives** |
| 0x57 | `DeleteRole_Re` | characters |  | **Sends** |
| 0x58 | `UndoDeleteRole` |  |  | **Receives** |
| 0x59 | `UndoDeleteRole_Re` | characters |  | **Sends** |
| 0x5A | `KeepAlive` | login, characters, world | both | **Receives and sends** |
| 0x5B | `PlayerBaseInfo` |  | client | **Receives** |
| 0x5C | `PlayerBaseInfo_Re` * | world | server | **Sends** |
| 0x60 | `PrivateChat` | world |  | **Receives and sends, not confirmed** |
| 0x62 | `PlayerBaseInfoCRC` |  |  |  |
| 0x63 | `PlayerBaseInfoCRC_Re` | world |  |  |
| 0x64 | `SetCustomData` |  |  | **Receives** |
| 0x65 | `SetCustomData_Re` | characters, world |  | **Sends** |
| 0x66 | `SetUIConfig` |  | client | **Receives** |
| 0x67 | `SetUIConfig_Re` | world | server | **Sends** |
| 0x68 | `GetUIConfig` |  | client | **Receives** |
| 0x69 | `GetUIConfig_Re` | world | server | **Sends** |
| 0x6B | `GetPlayerBriefInfo` |  | client | **Receives** |
| 0x6C | `GetPlayerBriefInfo_Re` | world | server | **Sends** |
| 0x74 | `GetCustomData` | characters, world |  | **Receives** |
| 0x75 | `GetCustomData_Re` | characters, world |  | **Sends** |
| 0x76 | `GetPlayerIDByName` |  |  | **Receives** |
| 0x77 | `GetPlayerIDByName_Re` | characters, world |  | **Sends** |
| 0x7B | `AnnounceForbidInfo` | login, characters, world |  |  |
| 0x80 | `SetHelpStates` |  | client | **Receives** |
| 0x81 | `SetHelpStates_Re` | world | server | **Sends** |
| 0x82 | `GetHelpStates` |  | client | **Receives** |
| 0x83 | `GetHelpStates_Re` | world | server | **Sends** |
| 0x85 | `WorldChat` | characters, world | server | **Sends, not confirmed** |
| 0x8A | `UserCoupon` |  |  |  |
| 0x8B | `UserCoupon_Re` | world |  |  |
| 0x8C | `UserCouponExchange` |  |  |  |
| 0x8D | `UserCouponExchange_Re` | world |  |  |
| 0x8F | `AccountLoginRecord` | characters | server | **Sends** |
| 0x90 | `UserAddCash` |  |  |  |
| 0x91 | `UserAddCash_Re` | world |  |  |
| 0x94 | `SSOGetTicket_Re` | characters, world |  |  |
| 0x95 | `QPAnnounceDiscount` | world |  |  |
| 0x96 | `QPGetActivatedServices` |  |  |  |
| 0x97 | `QPGetActivatedServices_Re` | world |  |  |
| 0x98 | `QPAddCash` |  |  |  |
| 0x99 | `QPAddCash_Re` | world |  |  |
| 0x9B | `PlayerPositionResetRqst` | characters |  |  |
| 0x9C | `ReportChat` |  |  |  |
| 0x9E | `PlayerNameUpdate` | world |  |  |
| 0xA1 | `PlayerAccuse` |  |  |  |
| 0xA2 | `PlayerAccuse_Re` | world |  |  |
| 0xA4 | `WaitQueueStateNotify` | characters |  |  |
| 0xA5 | `CancelWaitQueue` |  |  |  |
| 0xA6 | `CancelWaitQueue_Re` | characters |  |  |
| 0xA7 | `GameChannelOperation` | world |  |  |
| 0xCA | `AddFriend` |  |  |  |
| 0xCB | `AddFriend_Re` | world |  |  |
| 0xCC | `AddFriendRqst` | world |  |  |
| 0xCE | `GetFriends` |  | client | **Receives** |
| 0xCF | `GetFriends_Re` | world | server | **Sends, always empty** |
| 0xD0 | `SetGroupName` |  |  |  |
| 0xD1 | `SetGroupName_Re` | world |  |  |
| 0xD2 | `SetFriendGroup` |  |  |  |
| 0xD3 | `SetFriendGroup_Re` | world |  |  |
| 0xD4 | `DelFriend` |  |  |  |
| 0xD5 | `DelFriend_Re` | world |  |  |
| 0xD6 | `FriendStatus` | characters, world |  |  |
| 0xD9 | `GetSavedMsg` |  | client | **Receives** |
| 0xDA | `GetSavedMsg_Re` | world | server | **Sends, always empty** |
| 0xDB | `ChatRoomCreate` |  |  |  |
| 0xDC | `ChatRoomCreate_Re` | world |  |  |
| 0xDD | `ChatRoomInvite` | world |  |  |
| 0xDE | `ChatRoomInvite_Re` | world |  |  |
| 0xDF | `ChatRoomJoin` |  |  |  |
| 0xE0 | `ChatRoomJoin_Re` | world |  |  |
| 0xE1 | `ChatRoomLeave` | world |  |  |
| 0xE2 | `ChatRoomExpel` | world |  |  |
| 0xE3 | `ChatRoomSpeak` | world |  |  |
| 0xE4 | `ChatRoomList` |  |  |  |
| 0xE5 | `ChatRoomList_Re` | world |  |  |
| 0xE6 | `FriendExtList` | world | server | **Sends, always empty, not confirmed** |
| 0xE9 | `SendAUMail` |  |  |  |
| 0xEA | `SendAUMail_Re` | world |  |  |
| 0xEC | `AddFriendRemarks` | world |  |  |
| 0xED | `AddFriendRemarks_Re` | world |  |  |
| 0xEF | `UpdateEnemyList_Re` | world |  |  |
| 0xF0 | `GetEnemyList` | world | client | **Receives, no answer** |
| 0xF1 | `GetEnemyList_Re` | world |  |  |
| 0xF4 | `GetSavedMsg2` | world |  |  |
| 0xF5 | `GetSavedMsg2_Re` | world |  |  |
| 0x15E | `GMOnlineNum` |  |  |  |
| 0x15F | `GMOnlineNum_Re` | world |  |  |
| 0x160 | `GMListOnlineUser` |  |  |  |
| 0x161 | `GMListOnlineUser_Re` | world |  |  |
| 0x162 | `GMKickoutUser` |  |  |  |
| 0x163 | `GMKickoutUser_Re` | world |  |  |
| 0x164 | `GMShutup` |  |  |  |
| 0x165 | `GMShutup_Re` | world |  |  |
| 0x166 | `GMRestartServer` | world |  |  |
| 0x167 | `GMRestartServer_Re` | world |  |  |
| 0x168 | `GMKickoutRole` |  |  |  |
| 0x169 | `GMKickoutRole_Re` | world |  |  |
| 0x16A | `GMShutupRole` |  |  |  |
| 0x16B | `GMShutupRole_Re` | world |  |  |
| 0x16C | `GMToggleChat` |  |  |  |
| 0x16D | `GMToggleChat_Re` | world |  |  |
| 0x16E | `GMForbidRole` |  |  |  |
| 0x16F | `GMForbidRole_Re` | world |  |  |
| 0x170 | `Report2GM` |  |  |  |
| 0x171 | `Report2GM_Re` | world |  |  |
| 0x172 | `Complain2GM` |  |  |  |
| 0x173 | `Complain2GM_Re` | world |  |  |
| 0x17E | `GMGetPlayerConsumeInfo` |  |  |  |
| 0x17F | `GMGetPlayerConsumeInfo_Re` | world |  |  |
| 0x181 | `GMSetTimelessAutoLock` |  |  |  |
| 0x182 | `GMSetTimelessAutoLock_Re` | world |  |  |
| 0x191 | `StockCommission` |  |  |  |
| 0x195 | `StockBill` |  |  |  |
| 0x196 | `StockBill_Re` | world |  |  |
| 0x197 | `StockAccount` |  |  |  |
| 0x198 | `StockAccount_Re` | world |  |  |
| 0x199 | `StockCommission_Re` | world |  |  |
| 0x19A | `StockTransaction_Re` | world |  |  |
| 0x19B | `StockCancel` |  |  |  |
| 0x19C | `StockCancel_Re` | world |  |  |
| 0x1FB | `QueryUserPrivilege_Re` | world |  |  |
| 0x227 | `MatrixChallenge` | login |  |  |
| 0x228 | `MatrixResponse` |  |  |  |
| 0x259 | `SellPoint` |  |  |  |
| 0x25A | `SellPoint_Re` | world |  |  |
| 0x25B | `GetSellList` |  |  |  |
| 0x25C | `GetSellList_Re` | world |  |  |
| 0x25D | `SellCancel` |  |  |  |
| 0x25E | `SellCancel_Re` | world |  |  |
| 0x25F | `BuyPoint` |  |  |  |
| 0x260 | `BuyPoint_Re` | world |  |  |
| 0x262 | `AnnounceSellResult` | world |  |  |
| 0x26B | `FindSellPointInfo` |  |  |  |
| 0x26C | `FindSellPointInfo_Re` | world |  |  |
| 0x30E | `AutolockSet` |  |  |  |
| 0x30F | `AutolockSet_Re` | world |  |  |
| 0x320 | `AuctionOpen` |  |  |  |
| 0x321 | `AuctionOpen_Re` | world |  |  |
| 0x322 | `AuctionBid` |  |  |  |
| 0x323 | `AuctionBid_Re` | world |  |  |
| 0x324 | `AuctionList` |  |  |  |
| 0x325 | `AuctionList_Re` | world |  |  |
| 0x326 | `AuctionClose` |  |  |  |
| 0x327 | `AuctionClose_Re` | world |  |  |
| 0x328 | `AuctionGet` |  |  |  |
| 0x329 | `AuctionGet_Re` * | world |  |  |
| 0x330 | `AuctionAttendList` |  |  |  |
| 0x331 | `AuctionAttendList_Re` | world |  |  |
| 0x332 | `AuctionExitBid` |  |  |  |
| 0x333 | `AuctionExitBid_Re` | world |  |  |
| 0x334 | `AuctionGetItem` |  |  |  |
| 0x335 | `AuctionGetItem_Re` | world |  |  |
| 0x337 | `AuctionListUpdate` | world |  |  |
| 0x338 | `AuctionListUpdate_Re` | world |  |  |
| 0x352 | `BattleGetMap` |  | client | **Receives** |
| 0x353 | `BattleGetMap_Re` | world | server | **Sends, always empty** |
| 0x354 | `BattleChallenge` |  |  |  |
| 0x355 | `BattleChallenge_Re` | world |  |  |
| 0x356 | `BattleChallengeMap` |  |  |  |
| 0x357 | `BattleChallengeMap_Re` | world |  |  |
| 0x35C | `BattleEnter` |  |  |  |
| 0x35D | `BattleEnter_Re` | world |  |  |
| 0x362 | `BattleStatus` |  |  |  |
| 0x363 | `BattleStatus_Re` | world |  |  |
| 0x36B | `BattleObserverRequest` | world |  |  |
| 0x36C | `BattleObserverRequest_Re` | world |  |  |
| 0x384 | `PShopCreate` |  |  |  |
| 0x385 | `PShopCreate_Re` | world |  |  |
| 0x386 | `PShopBuy` |  |  |  |
| 0x387 | `PShopBuy_Re` | world |  |  |
| 0x388 | `PShopSell` |  |  |  |
| 0x389 | `PShopSell_Re` | world |  |  |
| 0x38A | `PShopCancelGoods` |  |  |  |
| 0x38B | `PShopCancelGoods_Re` | world |  |  |
| 0x38C | `PShopPlayerBuy` |  |  |  |
| 0x38D | `PShopPlayerBuy_Re` | world |  |  |
| 0x38E | `PShopPlayerSell` |  |  |  |
| 0x38F | `PShopPlayerSell_Re` | world |  |  |
| 0x390 | `PShopSetType` |  |  |  |
| 0x391 | `PShopSetType_Re` | world |  |  |
| 0x392 | `PShopActive` |  |  |  |
| 0x393 | `PShopActive_Re` | world |  |  |
| 0x394 | `PShopManageFund` |  |  |  |
| 0x395 | `PShopManageFund_Re` | world |  |  |
| 0x396 | `PShopDrawItem` |  |  |  |
| 0x397 | `PShopDrawItem_Re` | world |  |  |
| 0x398 | `PShopClearGoods` |  |  |  |
| 0x399 | `PShopClearGoods_Re` | world |  |  |
| 0x39A | `PShopSelfGet` |  |  |  |
| 0x39B | `PShopSelfGet_Re` * | world |  |  |
| 0x39C | `PShopPlayerGet` |  |  |  |
| 0x39D | `PShopPlayerGet_Re` * | world |  |  |
| 0x39E | `PShopList` |  |  |  |
| 0x39F | `PShopList_Re` | world |  |  |
| 0x3A0 | `PShopListItem` |  |  |  |
| 0x3A1 | `PShopListItem_Re` | world |  |  |
| 0x3B7 | `PlayerProfileGetProfileData` |  | client | **Receives, not confirmed** |
| 0x3B8 | `PlayerProfileGetProfileData_Re` | world | server | **Sends, always empty, not confirmed** |
| 0x3B9 | `PlayerProfileSetProfileData` |  |  |  |
| 0x3BA | `PlayerProfileGetMatchResult` |  |  |  |
| 0x3BB | `PlayerProfileGetMatchResult_Re` | world |  |  |
| 0x3C3 | `AutoTeamSetGoal_Re` | world | server | **Sends, not confirmed** |
| 0x3C8 | `AutoTeamPlayerLeave` | world | server | **Sends, not confirmed** |
| 0x44F | `PlayerChangeDS_Re` | characters, world |  |  |
| 0x450 | `ChangeDS_Re` | world |  |  |
| 0x451 | `KeyReestablish` |  |  |  |
| 0xBF4 | `PlayerRename_Re` | world |  |  |
| 0xBFA | `PlayerGivePresent_Re` | world |  |  |
| 0xBFD | `PlayerAskForPresent_Re` | world |  |  |
| 0xC00 | `PlayerRequiteFriend` |  |  |  |
| 0xC04 | `GetSoloChallengeRank_Re` | world |  |  |
| 0xC2E | `UniqueDataModifyBroadcast` | world |  |  |
| 0xFA1 | `TradeStart` | world |  |  |
| 0xFA2 | `TradeStart_Re` | world |  |  |
| 0xFA3 | `TradeStartRqst` | world |  |  |
| 0xFA4 | `TradeAddGoods` |  |  |  |
| 0xFA5 | `TradeAddGoods_Re` | world |  |  |
| 0xFA6 | `TradeRemoveGoods` |  |  |  |
| 0xFA7 | `TradeRemoveGoods_Re` | world |  |  |
| 0xFA8 | `TradeMoveObj` |  |  |  |
| 0xFA9 | `TradeMoveObj_Re` | world |  |  |
| 0xFAA | `TradeSubmit` |  |  |  |
| 0xFAB | `TradeSubmit_Re` | world |  |  |
| 0xFAC | `TradeConfirm` |  |  |  |
| 0xFAD | `TradeConfirm_Re` | world |  |  |
| 0xFAE | `TradeDiscard` |  |  |  |
| 0xFAF | `TradeDiscard_Re` | world |  |  |
| 0xFB0 | `TradeEnd` | world |  |  |
| 0x1068 | `CheckNewMail` |  | client | **Receives, no answer** |
| 0x1069 | `AnnounceNewMail` | world |  |  |
| 0x106A | `GetMailList` |  |  | **Receives** |
| 0x106B | `GetMailList_Re` | world |  | **Sends, always empty** |
| 0x106C | `GetMail` |  |  |  |
| 0x106D | `GetMail_Re` * | world |  |  |
| 0x106E | `GetMailAttachObj` |  |  |  |
| 0x106F | `GetMailAttachObj_Re` | world |  |  |
| 0x1070 | `DeleteMail` |  |  |  |
| 0x1071 | `DeleteMail_Re` | world |  |  |
| 0x1072 | `PreserveMail` |  |  |  |
| 0x1073 | `PreserveMail_Re` | world |  |  |
| 0x1074 | `PlayerSendMail` |  |  |  |
| 0x1075 | `PlayerSendMail_Re` | world |  |  |
| 0x1079 | `PlayerSendMassMail` |  |  |  |
| 0x10A4 | `CashLock` |  |  |  |
| 0x10A5 | `CashLock_Re` | world |  |  |
| 0x10A7 | `CashPasswordSet` |  |  |  |
| 0x10A8 | `CashPasswordSet_Re` | world |  |  |
| 0x10CE | `WebTradePrePost` |  |  |  |
| 0x10CF | `WebTradePrePost_Re` | characters, world |  |  |
| 0x10D1 | `WebTradePreCancelPost` |  |  |  |
| 0x10D2 | `WebTradePreCancelPost_Re` | characters, world |  |  |
| 0x10D4 | `WebTradeList` |  |  |  |
| 0x10D5 | `WebTradeList_Re` | world |  |  |
| 0x10D6 | `WebTradeGetItem` |  |  |  |
| 0x10D7 | `WebTradeGetItem_Re` | world |  |  |
| 0x10D8 | `WebTradeAttendList` |  |  |  |
| 0x10D9 | `WebTradeAttendList_Re` | world |  |  |
| 0x10DA | `WebTradeGetDetail` |  |  |  |
| 0x10DB | `WebTradeGetDetail_Re` * | characters, world |  |  |
| 0x10E4 | `WebTradeUpdate` |  |  |  |
| 0x10E5 | `WebTradeUpdate_Re` | world |  |  |
| 0x10E6 | `WebTradeRolePrePost` |  |  |  |
| 0x10E8 | `WebTradeRolePreCancelPost` |  |  |  |
| 0x10E9 | `WebTradeRoleGetDetail` |  |  |  |
| 0x10FF | `SysAuctionList` |  |  |  |
| 0x1100 | `SysAuctionList_Re` | world | server | **Sends, always empty, not confirmed** |
| 0x1101 | `SysAuctionGetItem` |  |  |  |
| 0x1102 | `SysAuctionGetItem_Re` | world |  |  |
| 0x1103 | `SysAuctionAccount` |  |  |  |
| 0x1104 | `SysAuctionAccount_Re` | world | server | **Sends, always empty, not confirmed** |
| 0x1105 | `SysAuctionBid` |  |  |  |
| 0x1106 | `SysAuctionBid_Re` | world |  |  |
| 0x1107 | `SysAuctionCashTransfer` |  |  |  |
| 0x1108 | `SysAuctionCashTransfer_Re` | world |  |  |
| 0x1136 | `CreateFactionFortress` |  |  |  |
| 0x1137 | `CreateFactionFortress_Re` | world |  |  |
| 0x113C | `FactionFortressEnter` |  |  |  |
| 0x113E | `FactionFortressList` |  |  |  |
| 0x113F | `FactionFortressList_Re` | world |  |  |
| 0x1140 | `FactionFortressChallenge` |  |  |  |
| 0x1141 | `FactionFortressChallenge_Re` | world |  |  |
| 0x1143 | `FactionFortressBattleList` |  |  |  |
| 0x1144 | `FactionFortressBattleList_Re` | world |  |  |
| 0x1145 | `FactionFortressGet` |  |  |  |
| 0x1146 | `FactionFortressGet_Re` | world |  |  |
| 0x114F | `FactionResourceBattlePlayerQueryResult` | world |  |  |
| 0x1152 | `FactionResourceBattleGetMap` |  | client | **Receives** |
| 0x1153 | `FactionResourceBattleGetMap_Re` | world | server | **Sends, always empty** |
| 0x1154 | `FactionResourceBattleGetRecord` |  |  |  |
| 0x1155 | `FactionResourceBattleGetRecord_Re` | world |  |  |
| 0x1156 | `FactionResourceBattleNotifyPlayerEvent` | world |  |  |
| 0x1157 | `FactionFortressUnlock` | world |  |  |
| 0x1158 | `FactionFortressUnlock_Re` | world |  |  |
| 0x1196 | `FactionCreate_Re` | world |  |  |
| 0x1197 | `FactionListMember_Re` | world |  |  |
| 0x1198 | `FactionApplyJoin_Re` | characters, world |  |  |
| 0x1199 | `FactionAcceptJoin_Re` | characters, world |  |  |
| 0x119A | `FactionExpel_Re` | characters, world |  |  |
| 0x119B | `FactionBroadcastNotice_Re` | characters, world |  |  |
| 0x119C | `FactionChangProclaim_Re` | characters, world |  |  |
| 0x119D | `FactionMasterResign_Re` | characters, world |  |  |
| 0x119E | `FactionAppoint_Re` | characters, world |  |  |
| 0x119F | `FactionResign_Re` | characters, world |  |  |
| 0x11A0 | `FactionLeave_Re` | characters, world |  |  |
| 0x11A1 | `FactionUpgrade_Re` | characters, world |  |  |
| 0x11A2 | `FactionDegrade_Re` | characters, world |  |  |
| 0x11A3 | `FactionDismiss_Re` | characters, world |  |  |
| 0x11A4 | `FactionRename_Re` | characters, world |  |  |
| 0x11A5 | `FactionAllianceApply_Re` | world |  |  |
| 0x11A6 | `FactionAllianceReply_Re` | world |  |  |
| 0x11A7 | `FactionHostileApply_Re` | world |  |  |
| 0x11A8 | `FactionHostileReply_Re` | world |  |  |
| 0x11A9 | `FactionRemoveRelationApply_Re` | world |  |  |
| 0x11AA | `FactionRemoveRelationReply_Re` | world |  |  |
| 0x11AB | `FactionListRelation_Re` | world |  |  |
| 0x11AC | `FactionRelationRecvApply` | world |  |  |
| 0x11AD | `FactionRelationRecvReply` | world |  |  |
| 0x11AE | `FactionDelayExpelAnnounce` | world |  |  |
| 0x11B4 | `FactionRenameAnnounce` | world |  |  |
| 0x1298 | `CountryBattleMove` |  |  |  |
| 0x1299 | `CountryBattleMove_Re` | world |  |  |
| 0x129A | `CountryBattleSyncPlayerLocation` | world |  |  |
| 0x129F | `CountryBattleGetMap` |  |  |  |
| 0x12A0 | `CountryBattleGetMap_Re` | world |  |  |
| 0x12A2 | `CountryBattleGetPlayerLocation` |  |  |  |
| 0x12A4 | `CountryBattleGetConfig` |  |  |  |
| 0x12A5 | `CountryBattleGetConfig_Re` | world |  |  |
| 0x12A6 | `CountryBattleGetScore` |  |  |  |
| 0x12A7 | `CountryBattleGetScore_Re` | world |  |  |
| 0x12A8 | `CountryBattlePreEnterNotify` | world |  |  |
| 0x12A9 | `CountryBattlePreEnter` |  |  |  |
| 0x12AA | `CountryBattleResult` | world |  |  |
| 0x12AB | `CountryBattleReturnCapital` |  |  |  |
| 0x12AC | `CountryBattleSingleBattleResult` | world |  |  |
| 0x12AD | `CountryBattleKingAssignAssault` |  |  |  |
| 0x12AE | `CountryBattleKingAssignAssault_Re` | world |  |  |
| 0x12AF | `CountryBattleKingResetBattleLimit` |  |  |  |
| 0x12B0 | `CountryBattleGetBattleLimit` |  |  |  |
| 0x12B1 | `CountryBattleGetBattleLimit_Re` | world |  |  |
| 0x12B2 | `CountryBattleGetKingCommandPoint` |  |  |  |
| 0x12B3 | `CountryBattleGetKingCommandPoint_Re` | world |  |  |
| 0x12B4 | `GetCNetServerConfig` |  |  |  |
| 0x12B5 | `GetCNetServerConfig_Re` | world |  |  |
| 0x12C3 | `FactionChat` | characters, world |  |  |
| 0x12C4 | `FactionOPRequest` |  | client | **Receives, no answer** |
| 0x12C5 | `FactionOPRequest_Re` | world |  |  |
| 0x12CC | `FactionAcceptJoin` |  |  |  |
| 0x12CD | `FactionInviteJoin` | world |  |  |
| 0x12CE | `GetFactionBaseInfo` |  | client | **Receives, not used yet** |
| 0x12CF | `GetFactionBaseInfo_Re` | world | server | **Ready, not used yet** |
| 0x12D0 | `GetPlayerFactionInfo` | world |  |  |
| 0x12D1 | `GetPlayerFactionInfo_Re` * | world | server | **Sends** |
| 0x12D3 | `FactionListOnline` |  |  |  |
| 0x12D4 | `FactionListOnline_Re` | world |  |  |
| 0x12D9 | `FactionAllianceChat` | world |  |  |
| 0x12F4 | `KEGetStatus` |  |  |  |
| 0x12F5 | `KEGetStatus_Re` | world |  |  |
| 0x12F6 | `KECandidateApply` |  |  |  |
| 0x12F7 | `KECandidateApply_Re` | world |  |  |
| 0x12FA | `KEVoting` |  |  |  |
| 0x12FB | `KEVoting_Re` | world |  |  |
| 0x1309 | `TankBattlePlayerApply_Re` | world |  |  |
| 0x1311 | `TankBattlePlayerGetRank` |  |  |  |
| 0x1312 | `TankBattlePlayerGetRank_Re` | world |  |  |
| 0x1328 | `RefListReferrals` |  |  |  |
| 0x1329 | `RefListReferrals_Re` | world |  |  |
| 0x132A | `RefWithdrawBonus` |  |  |  |
| 0x132B | `RefWithdrawBonus_Re` | world |  |  |
| 0x132C | `RefGetReferenceCode` |  |  |  |
| 0x132D | `RefGetReferenceCode_Re` | world |  |  |
| 0x1358 | `GetRewardList` |  |  |  |
| 0x1359 | `GetRewardList_Re` | world |  |  |
| 0x135A | `ExchangeConsumePoints` |  |  |  |
| 0x135B | `ExchangeConsumePoints_Re` | world |  |  |
| 0x135C | `RewardMatureNotice` | world |  |  |
| 0x1389 | `ACReport` |  | client | **Receives, no answer** |
| 0x138B | `ACRemoteCode` | characters, world | server |  |
| 0x13A7 | `ACQuestion` | characters, world |  |  |
| 0x13A8 | `ACAnswer` |  |  |  |
| 0x145C | `MNFactionBattleApply_Re` | world |  |  |
| 0x1478 | `MNGetDomainData` | world |  |  |
| 0x1479 | `MNGetDomainData_Re` | world |  |  |
| 0x147A | `MNGetPlayerLastEnterInfo` | world |  |  |
| 0x147B | `MNGetPlayerLastEnterInfo_Re` | world |  |  |
| 0x147C | `MNGetFactionBriefInfo` | world |  |  |
| 0x147D | `MNGetFactionBriefInfo_Re` | world |  |  |
| 0x147E | `MNGetTopList` | world |  |  |
| 0x147F | `MNGetTopList_Re` | world |  |  |
| 0x1480 | `MNGetFactionInfo` | world |  |  |
| 0x1481 | `MNGetFactionInfo_Re` * | world |  |  |
| 0x149E | `LDDomainBattleEnterSuccessNotice` | characters, world |  |  |
| 0x14A1 | `LDBattleListOperate` | world |  |  |
| 0x14A2 | `LDBattleListClientNotice` | world |  |  |
| 0x14A5 | `LDBattleTeamClientNotice` | world |  |  |
| 0x14A6 | `ClientGetBattleInfo` | world |  |  |
| 0x14A7 | `LDBattleEnterNotice` | world |  |  |
| 0x14A8 | `MNBattleListNotice` | world |  |  |
| 0x14A9 | `MNBattleListRequest` | world |  |  |
| 0x14AA | `LDBattleRoomPrepare` | world |  |  |
| 0x14AB | `LDBattleClientOperate` | world |  |  |
| 0x14AC | `LDBattleUpdateRoomList` | world |  |  |
| 0x14AD | `LDBattleClientState` | world |  |  |
| 0x14AE | `LDBattleClientOperateNotice` | world |  |  |
| 0x14AF | ? | world |  |  |
| 0x14B0 | `LDBattlePersonList` | characters, world |  |  |
| 0x14B3 | `LDBattleObInfo` | world |  |  |
| 0x14E7 | ? | world |  |  |
| 0x14EC | `HomeQuery` | world |  |  |
| 0x14ED | ? | world |  |  |
| 0x14EE | ? | world |  |  |
| 0x14F0 | `HomeEquipItem` | world |  |  |
| 0x14F1 | `HomeEditEnd` | world |  |  |
| 0x14FD | `HomeFactoryProduce` | world |  |  |
| 0x14FF | `HomeSceneElements` | world |  |  |
| 0x1502 | `HomeSyncNoticeClient` | world |  |  |
| 0x1503 | `HomeFactoryUpgrade` | world |  |  |
| 0x1505 | `HomeReSelectFactoryType` | world |  |  |
| 0x1506 | `HomePublishFoundryFormulas` | world |  |  |
| 0x150A | `HomeFoundryFormulasSync` | world |  |  |
| 0x150B | `HomeRemoveFoundryFormulas` |  |  |  |
| 0x150C | `HomeReceiveFoundryMoney` |  |  |  |
| 0x150D | `HomePurchaseUpgrade` | world |  |  |
| 0x150E | `HomePurchaseProduce` | world |  |  |
| 0x150F | `HomeFoundryFactoryProduceRequest` | world |  |  |
| 0x1510 | `HomeFoundryQuery` | world |  |  |
| 0x1511 | `HomeReName` |  |  |  |
| 0x1512 | `HomeSetPrivilege` |  |  |  |
| 0x1513 | `HomeAddClean` |  |  |  |
| 0x1515 | `HomeVisitorQuery` | world |  |  |
| 0x1516 | `HomeVisitorInfo` | world |  |  |
| 0x1517 | `HomeBrowseInfoQuery` | world | client | **Receives, not confirmed** |
| 0x1518 | `HomeResourceFactoryStorage` | world |  |  |
| 0x1519 | `HomeResourceFactoryUpgrade` | world |  |  |
| 0x151A | `HomeResourceProduce` |  |  |  |
| 0x151B | `HomeResourceProduceCancel` | world |  |  |
| 0x151C | `HomeResourceGetInfo` | world |  |  |
| 0x151D | `HomeResourceHarvest` | world |  |  |
| 0x151E | `HomeUpgrade` | world |  |  |
| 0x151F | `HomeMapUnlock` | world |  |  |
| 0x1521 | `HomeEditRes` | world |  |  |
| 0x1522 | `HomeBrowseInfoQuery_Re`* | world | server | **Ready, not used yet** |
| 0x1524 | `HomeUnEquipItem` |  |  |  |
| 0x1525 | `HomePraise` | world |  |  |
| 0x152B | `HomeBattleMatchStart` | world |  |  |
| 0x152D | `HomeLadderClientNotify` | world |  |  |
| 0x152E | `HomeBattleStart` | world |  |  |
| 0x152F | `HomeBattleEnd` | world |  |  |
| 0x1532 | `HomeGuardMonsterHatch` | world |  |  |
| 0x1533 | `HomeGuardMonsterShuffleAttribute` | world |  |  |
| 0x1534 | `HomeGuardMonsterAddEnergy` | world |  |  |
| 0x1535 | `HomeGuardMonsterUpgrade` | world |  |  |
| 0x1536 | `HomeGuardMonsterShowPointHang` | world |  |  |
| 0x1537 | `HomeGuardMonsterShowPointTakeDown` | world |  |  |
| 0x1538 | `HomeGuardMonsterBattleMatchTimesAdd` | world |  |  |
| 0x1539 | `HomeGuardMonsterAppoint` | world |  |  |
| 0x153A | `HomeGuardMonsterWinRewardGet` | world |  |  |
| 0x153B | `HomeGuardMonsterScoreRewardGet` | world |  |  |
| 0x153C | `HomeLadderQuery` | world |  |  |
| 0x153D | `HomeBattleRecordSync` | world |  |  |
| 0x153F | `HomeBattleMatchCropperSelect` |  |  |  |
| 0x1540 | `HomeBattleInfoSync` | world |  |  |
| 0x154D | `HomeMirrorOperate` |  |  |  |
| 0x154E | `HomeMirrorSyncToClient` | world |  |  |
| 0x1567 | `HomeSkinUpdate` | world |  |  |
| 0x1568 | `HomeResourceTransform` | world |  |  |
| 0x1569 | `HomeStorehouseTakeOut` | world |  |  |
| 0x156A | `HomeBattleScoreTopListQuery` | world |  |  |
| 0x156B | `HomeBattleScoreTopListQuery_Re` | world |  |  |
| 0x157D | `RedEnvelopeDeliver` | world |  |  |
| 0x157F | `RedEnvelopeLatestGet` | world |  |  |
| 0x1580 | `RedEnvelopeLatestGet_Re` * | world |  |  |
| 0x1581 | `RedEnvelopeErrNotice` | world |  |  |
| 0x1583 | ? | world |  |  |
| 0x1584 | `RedEnvelopeGrab` | world |  |  |
| 0x1585 | `RedEnvelopeGrab_Re` * | world |  |  |
| 0x1587 | `RedEnvelopeTakeLeft` | world |  |  |
| 0x1589 | `RedEnvelopeCancel` | world |  |  |
| 0x158A | `RedEnvelopeCancel_Re` * | world |  |  |
| 0x158B | ? | world |  |  |
| 0x158D | `BroadCastPrivateChat` |  |  |  |
| 0x158F | ? | world |  |  |
| 0x15A9 | `LotteryTicketLuckyAwardBroadCast` | world |  |  |
| 0x15AB | `LotteryTicketFloorInfoGet` | world |  |  |
| 0x15AC | `LotteryTicketFloorInfoGet_Re` | world |  |  |
| 0x15BB | `DShow_SendGift_Notify` |  |  |  |
| 0x15D5 | `ArenaClientNotify` | world |  |  |
| 0x15D7 | `ArenaTeamCreate` | world |  |  |
| 0x15D9 | `ArenaTeamInviteRequest` | world |  |  |
| 0x15DB | `ArenaTeamInvite` | world |  |  |
| 0x15DD | `ArenaTeamLeave` | world |  |  |
| 0x15DF | `ArenaTeamKickout` | world |  |  |
| 0x15E1 | `ArenaTeamCaptainTransfer` | world |  |  |
| 0x15E3 | `ArenaTeamMatch` | world |  |  |
| 0x15EC | `ArenaBattleInfoNotifyClient` | world |  |  |
| 0x15F5 | `ArenaQuery` | world | client | **Receives** |
| 0x15F6 | `ArenaQuery_Re` | world | server | **Sends, always empty** |
| 0x15F7 | ? | world |  |  |
| 0x15F8 | `ArenaPlayerDataNotify` | world |  |  |
| 0x15F9 | `ArenaTeamAndPlayerDataNotify` | world |  |  |
| 0x15FA | `ArenaRewardMoneyGet` |  |  |  |
| 0x1610 | `ArenaMatchCancelNotify` | world |  |  |
| 0x161A | `ArenaPlayerTopListQuery` | world |  |  |
| 0x161B | `ArenaPlayerTopListQuery_Re` | world |  |  |
| 0x161C | `ArenaTeamTopListQuery` | world |  |  |
| 0x161D | `ArenaTeamTopListQuery_Re` | world |  |  |
| 0x161E | `ArenaTeamTopListDetailQuery` | world |  |  |
| 0x161F | `ArenaTeamTopListDetailQuery_Re` | world |  |  |
| 0x1620 | `ArenaPlayerTotalInfoQuery` | world |  |  |
| 0x1621 | `ArenaPlayerTotalInfoQuery_Re` | world |  |  |
| 0x1631 | `ArenaOnlineInfoNotify` | world |  |  |
| 0x1633 | `ArenaTeamMatchPlayerCancel` |  |  |  |
| 0x1683 | `EffigyQuery` | world |  |  |
| 0x1684 | `EffigyQuery_Re` | world |  |  |
| 0x1696 | `FactionFieldBattleDeclare` | world |  |  |
| 0x1698 | `FactionFieldBattleAgainst` | world |  |  |
| 0x169D | `FactionFieldBattleAllianceInviteApply` | world |  |  |
| 0x169E | `FactionFieldBattleAllianceInviteReply` | world |  |  |
| 0x169F | `FactionFieldBattleDataQuery` | world |  |  |
| 0x16A0 | `FactionFieldBattleDataQuery_Re` | world |  |  |
| 0x16A1 | `FactionFieldBattleCombatInfoQuery` | world |  |  |
| 0x16A2 | `FactionFieldBattleCombatInfoQuery_Re` | world |  |  |
| 0x16A4 | `FactionFieldBattleNotify` | world |  |  |
| 0x16AE | `DriftBottleGet_Re` | world |  |  |
| 0x16B0 | `DriftBottleBroadcast_Re` | world |  |  |
| 0x16DD | `FactionRecruitList_Re` | world |  |  |
| 0x16DE | `FactionRecruitApplyList_Re` | world |  |  |
| 0x16E0 | `FactionRecruitOpResult` | world |  |  |
| 0x16E1 | `FactionRecruitSelf_Re` | world |  |  |
| 0x16EB | `FactionFieldBattleIDQuery_Re` | world |  |  |
| 0x16EC | `FactionFieldBattleIDQuery` | world |  |  |
| 0x16ED | `FactionFieldBattleCombatInfoQuery_Re2` | world |  |  |
| 0x16EE | `FactionFieldBattleCombatInfoQuery2` | world |  |  |
| 0x16F9 | ? | world |  |  |
| 0x16FA | `FactionStoreHouseList_Re` | world |  |  |
| 0x16FB | `FactionDivideHouseListMaster_Re` | world |  |  |
| 0x16FC | `FactionDivideHouseListMember_Re` | world |  |  |
| 0x1707 | `FactionLogRequest` | world |  |  |
| 0x1708 | `FactionLogRequest_Re` | world |  |  |
| 0x1709 | `FactionSignalNotify` | world |  |  |
| 0x170A | `FactionSignalRequest` | world | client | **Receives, no answer** |
| 0x170C | `FactionTargetFinishNotify` | world |  |  |
| 0x173E | `FactionCrossBattleRegister` | world |  |  |
| 0x173F | `FactionCrossBattleDeclare` | world |  |  |
| 0x1740 | `FactionCrossBattleAgainst` | world |  |  |
| 0x1741 | `GetFactionCrossBriefInfo` | world |  |  |
| 0x1742 | `GetFactionCrossBriefInfo_Re` | world |  |  |
| 0x1743 | `GetFactionCrossInfo` | world |  |  |
| 0x1744 | `GetFactionCrossInfo_Re` | world |  |  |
| 0x1745 | `FactionCrossBattleNotify` | world |  |  |
| 0x177C | `ApprenticeCancelLeave` | world |  |  |
| 0x177E | `ApprenticeLeave` | world |  |  |
| 0x178A | `MasterApprenticeQuery` | world |  |  |
| 0x178B | ? | world |  |  |
| 0x178C | ? | world |  |  |
| 0x178D | `MasterApprenticeErrorMessage` | world |  |  |
| 0x178F | `MasterApprenticeOnlineQuery` | world |  |  |
| 0x1790 | `MasterApprenticeOnlineQuery_Re` | world |  |  |
| 0x1791 | `MasterKickoutApprentice` | world |  |  |
| 0x179A | `MasterApprenticeRecruitQuery` | world |  |  |
| 0x179B | `MasterApprenticeRecruitQuery_Re` | world |  |  |
| 0x179C | `MasterApprenticeSelfRecruitApplyQuery` | world |  |  |
| 0x179D | `MasterApprenticeSelfRecruitApplyQuery_Re` | world |  |  |
| 0x17A5 | `MasterCancelKickoutApprentice` | world |  |  |
| 0x17A6 | `MasterApprenticeTopListQuery` | world |  |  |
| 0x17A7 | `MasterApprenticeTopListQuery_Re` | world |  |  |
| 0x17A8 | `ApprenticeHistoryQuery` | world |  |  |
| 0x17A9 | `ApprenticeHistoryQuery_Re` | world |  |  |
| 0x17AA | `MasterApprenticeSelfRecruitApplyBriefQuery` | world |  |  |
| 0x17AB | `MasterApprenticeSelfRecruitApplyBriefQuery_Re` | world |  |  |
| 0x17DB | `SpouseSignIn` | world |  |  |
| 0x17DC | `SpouseQuery` | world | client | **Receives, no answer** |
| 0x17DD | `SpouseSync` | world |  |  |
| 0x17DE | `SpouseDivorceConfirm` | world |  |  |
| 0x17DF | `SpouseDivorceCancel` | world |  |  |
| 0x17E4 | `SpouseLastLoginQuery` | world |  |  |
| 0x17E5 | `SpouseLastLoginQuery_Re` | world |  |  |
| 0x17E6 | `SpouseMessage` | world |  |  |
| 0x180C | `ReqRedBookRank_Re` | world |  |  |
| 0x1818 | `GetCampRank_Re` | world |  |  |
| 0x181E | `GetCampKillRank_Re` | world |  |  |
| 0x1821 | `FactionChangeCampNotice` | world |  |  |
| 0x1825 | `QueryWardrobeInfo` | world |  |  |
| 0x182E | `PeakGameQueryRe` | world |  |  |
| 0x1831 | `PeakClientNotice` | world |  |  |
| 0x1832 | `PeakClientRequest` | world | client | **Receives, no answer** |
| 0x183A | `CrossMatchTeamInfo` | world |  |  |
| 0x1845 | `CrossMatchActCount` | world | client | **Receives** |
| 0x1846 | `CrossMatchActCount_Re` | world | server | **Sends, always empty** |
| 0x1848 | `CrossMatchActTime` | world |  |  |
| 0x1849 | `CrossMatchActTime_Re` | world |  |  |
| 0x18A6 | `PRelicShopSellList` | world |  |  |
| 0x18A7 | `PRelicShopSellList_Re` | world |  |  |
| 0x18A8 | `PRelicShopQuery` | world |  |  |
| 0x18A9 | `PRelicShopQuery_Re` | world |  |  |
| 0x18AA | `PRelicShopCanObtainCash` | world |  |  |
| 0x18AB | `PRelicShopCanObtainCash_Re` | world |  |  |
| 0x18AD | `PRelicShopGetSellRecord` | world |  |  |
| 0x18AE | `PRelicShopGetSellRecord_Re` | world |  |  |
| 0x18AF | `PRelicShopGetDetail` | world |  |  |
| 0x18B0 | `PRelicShopGetDetail_Re` | world |  |  |
| 0x18B1 | `PRelicShopGetRecommendList` | world |  |  |
| 0x18B2 | `PRelicShopGetRecommendList_Re` | world |  |  |
| 0x18B6 | `PRelicShopAdvancedQuery` | world |  |  |
| 0x18B7 | `PRelicShopAdvancedQuery_Re` | world |  |  |
| 0x1901 | `QueryIllustrationInfo` | world | server | **Sends, always empty, not confirmed** |
| 0x76C0 | `CrossRoomCreate` | world |  |  |
| 0x76C1 | `CrossRoomRe` | world |  |  |
| 0x76C2 | `GetCrossRoomInfo` | world |  |  |
| 0x76C3 | `GetCrossRoomInfo_Re` | world |  |  |
| 0x76C4 | `CrossRoomJoin` | world |  |  |
| 0x76C6 | `CrossRoomExit` | world |  |  |
| 0x76C7 | `CrossRoomChangeName` | world |  |  |
| 0x76C8 | `CrossRoomChangePassword` | world |  |  |
| 0x76C9 | `CrossRoomInfo` | world |  |  |
| 0x76CA | `CrossRoomStart` | world |  |  |
| 0x76CB | `CrossRoomChangeTeam` | world |  |  |
| 0x76CC | `CrossRoomKickOut` | world |  |  |
| 0x76CD | `CrossRoomDisband` | world |  |  |
| 0x76CE | `CrossRoomLeaveRoom` | world |  |  |
| 0x76D2 | `CrossRoomEnterNotice` | world |  |  |
| 0x76D4 | `CrossRoomEnter` | world |  |  |
| 0x76DA | `CrossRoomChangePingheng` | world |  |  |
| 0x7724 | `QueryCommonRankInfo` | world |  |  |
| 0x7725 | `QueryCommonRankInfo_Re` | world |  |  |
| 0x7727 | `QueryPlayerExtraInfo` | world |  |  |
| 0x7728 | `QueryPlayerExtraInfo_Re` | world |  |  |
| 0x7731 | `QueryPlayerFlowerRank` | world |  |  |
| 0x7732 | `QueryPlayerFlowerRank_Re` | world |  |  |
| 0x7792 | `BlackModNotice` | world |  |  |

These classes exist in the client, but their number was not found. Some of them
are the `?` above: `ApprenticeQuery_Re`, `ArenaTeamDataNotify`, `FactionExtraClientNotify`, `HomeBrief`, `HomeDetail`, `LDBattleRoomState`, `MasterQuery_Re`, `RedEnvelopeDataUpdate`, `RedEnvelopeDeliver_Re`, `RedEnvelopeTakeLeft_Re`, `SSOGetTicket`.

## Game messages from the server

They travel inside packet 0x00 and carry what happens in the world. **Name in
the client** is what the client calls them in its own log.

**Size** is in bytes, without the message number. **Used** tells if the client
does something with the message.

| Id | Name in the client | Size | Used | Recorded | Name in AngelEmu | AngelEmu |
|---|---|---|---|---|---|---|
| 0x00 | `PLAYER_INFO_1` | varies | yes |  |  |  |
| 0x01 | `PLAYER_INFO_2` |  | no |  |  |  |
| 0x02 | `PLAYER_INFO_3` |  | no |  |  |  |
| 0x03 | `PLAYER_INFO_4` |  | no |  |  |  |
| 0x04 | `PLAYER_INFO_1_LIST` | varies | yes | yes | `CharactersNearbyData` | **Sends, not confirmed** |
| 0x05 | `PLAYER_INFO_2_LIST` |  | no |  |  |  |
| 0x06 | `PLAYER_INFO_3_LIST` |  | no |  |  |  |
| 0x07 | `PLAYER_INFO_23_LIST` |  | no |  |  |  |
| 0x08 | `SELF_INFO_1` | varies | yes | yes | `OwnCharacterData` | **Sends** |
| 0x09 | `NPC_INFO_LIST` | varies | yes | yes | `NpcsNearbyData` | **Sends** |
| 0x0A | `MATTER_INFO_LIST` | varies | yes | yes | `ItemsNearbyData` | **Sends, not confirmed** |
| 0x0B | `NPC_ENTER_SLICE` | varies | yes | yes | `NpcAppearedData` | **Sends** |
| 0x0C | `PLAYER_ENTER_SLICE` | varies | yes | yes | `CharacterAppearedData` | **Sends, not confirmed** |
| 0x0D | `OBJECT_LEAVE_SLICE` | 4 | yes | yes | `CharacterDisappearedData` | **Sends, not confirmed** |
| 0x0E | `NOTIFY_HOSTPOS` | 20 | yes | yes | `OwnPlaceData` | **Sends** |
| 0x0F | `OBJECT_MOVE` | 21 | yes | yes | `CharacterMovedData` | **Sends** |
| 0x10 | `NPC_ENTER_WORLD` | varies | yes | yes | `NpcRespawnedData` | **Sends, not confirmed** |
| 0x11 | `PLAYER_ENTER_WORLD` | varies | yes | yes | `CharacterEnteredData` | **Sends, not confirmed** |
| 0x12 | `MATTER_ENTER_WORLD` | varies | yes | yes | `ItemAppearedData` | **Sends** |
| 0x13 | `PLAYER_LEAVE_WORLD` | 4 | yes |  |  |  |
| 0x14 | `NPC_DIED` | 8 | yes | yes | `NpcDiedData` | **Sends** |
| 0x15 | `OBJECT_DISAPPEAR` | 4 | yes | yes | `GroundItemGoneData` | **Sends, not confirmed** |
| 0x16 | `OBJECT_STARTATTACK` |  | no |  |  |  |
| 0x17 | `HOST_STOPATTACK` | 4 | yes | yes | `AttackStoppedData` | **Sends** |
| 0x18 | `HOST_ATTACKRESULT` | 17 | yes | yes | `AttackResultData` | **Sends** |
| 0x19 | `ERROR_MESSAGE` | 4 | yes | yes | `RefusedData` | **Sends, not confirmed** |
| 0x1A | `HOST_ATTACKED` | 18 | yes | yes | `OwnDamageData` | **Sends** |
| 0x1B | `PLAYER_DIED` | 8 | yes |  | `CharacterDiedData` | **Sends, not confirmed** |
| 0x1C | `HOST_DIED` | 16 | yes |  | `OwnDeathData` | **Sends** |
| 0x1D | `PLAYER_REVIVE` | 18 | yes |  | `CharacterRevivedData` | **Sends** |
| 0x1E | `PICKUP_MONEY` | 5 | yes | yes | `MoneyPickedUpData` | **Sends, not confirmed** |
| 0x1F | `PICKUP_ITEM` | 22 | yes | yes | `ItemReceivedData` | **Sends** |
| 0x20 | `PLAYER_INFO_00` | 40 | yes | yes | `CharacterStatusData` | **Sends, not confirmed** |
| 0x21 | `NPC_INFO_00` | 24 | yes | yes | `NpcStatusData` | **Sends** |
| 0x22 | `OUT_OF_SIGHT_LIST` | varies | yes | yes | `ManyDisappearedData` | **Sends, not confirmed** |
| 0x23 | `OBJECT_STOP_MOVE` | 20 | yes | yes | `CharacterStoppedData` | **Sends, not confirmed** |
| 0x24 | `RECEIVE_EXP` | 8 | yes | yes | `ExperienceGainedData` | **Sends** |
| 0x25 | `LEVEL_UP` | 4 | yes | yes | `LevelUpData` | **Sends, not confirmed** |
| 0x26 | `SELF_INFO_00` | 44 | yes | yes | `OwnStatusData` | **Sends** |
| 0x27 | `UNSELECT` | varies | yes | yes | `TargetClearedData` | **Sends, not confirmed** |
| 0x28 | `OWN_ITEM_INFO` | varies | yes | yes | `ItemDetailsData` | **Sends** |
| 0x29 | `EMPTY_ITEM_SLOT` | 2 | yes |  |  |  |
| 0x2A | `OWN_IVTR_DATA` | varies | yes | yes | `BagContentData` | **Sends, not confirmed** |
| 0x2B | `OWN_IVTR_DETAIL_DATA` | varies | yes | yes | `BagData` | **Sends** |
| 0x2C | `EXG_IVTR_ITEM` | 2 | yes |  | `ItemsExchangedData` | **Sends** |
| 0x2D | `MOVE_IVTR_ITEM` | 6 | yes |  | `ItemMovedData` | **Sends** |
| 0x2E | `PLAYER_DROP_ITEM` | 11 | yes | yes | `ItemLostData` | **Sends** |
| 0x2F | `EXG_EQUIP_ITEM` | 2 | yes |  | `EquipmentExchangedData` | **Sends, not confirmed** |
| 0x30 | `EQUIP_ITEM` | 10 | yes | yes | `ItemEquippedData` | **Sends** |
| 0x31 | `MOVE_EQUIP_ITEM` | 6 | yes |  |  |  |
| 0x32 | `OWN_EXT_PROP` | 460 | yes | yes | `OwnPropertiesData` | **Sends** |
| 0x33 | `ADD_STATUS_POINT` | 20 | yes | yes | `AttributesAddedData` | **Sends, not confirmed** |
| 0x34 | `SELECT_TARGET` | 4 | yes | yes | `TargetSelectedData` | **Sends** |
| 0x35 | `PLAYER_EXT_PROP_BASE` | 40 | yes |  |  |  |
| 0x36 | `PLAYER_EXT_PROP_MOVE` | 20 | yes | yes | `OwnSpeedData` | **Sends** |
| 0x37 | `PLAYER_EXT_PROP_ATK` | 72 | yes |  |  |  |
| 0x38 | `PLAYER_EXT_PROP_DEF` | 32 | yes |  |  |  |
| 0x39 | `TEAM_LEADER_INVITE` | 10 | yes |  |  |  |
| 0x3A | `TEAM_REJECT_INVITE` | 4 | yes |  |  |  |
| 0x3B | `TEAM_JOIN_TEAM` | 6 | yes |  |  |  |
| 0x3C | `TEAM_MEMBER_LEAVE` | 10 | yes |  |  |  |
| 0x3D | `TEAM_LEAVE_PARTY` | 6 | yes |  |  |  |
| 0x3E | `TEAM_NEW_MEMBER` | 4 | yes |  |  |  |
| 0x3F | `TEAM_LEADER_CACEL_PARTY` | 4 | no |  |  |  |
| 0x40 | `TEAM_MEMBER_DATA` | varies | yes |  |  |  |
| 0x41 | `TEAM_MEMBER_POS` | 21 | yes |  |  |  |
| 0x42 | `EQUIP_DATA` | varies | yes | yes | `EquipmentData` | **Sends** |
| 0x43 | `EQUIP_DATA_CHANGED` | varies | yes | yes | `EquipmentChangedData` | **Sends, not confirmed** |
| 0x44 | `EQUIP_DAMAGED` | 2 | yes |  |  |  |
| 0x45 | `TEAM_MEMBER_PICKUP` | 12 | yes |  |  |  |
| 0x46 | `NPC_GREETING` | 4 | yes | yes | `NpcGreetingData` | **Sends** |
| 0x47 | `NPC_SERVICE_CONTENT` | varies | yes |  |  |  |
| 0x48 | `PURCHASE_ITEM` | varies | yes | yes | `ItemsPurchasedData` | **Sends, not confirmed** |
| 0x49 | `ITEM_TO_MONEY` | 22 | yes |  | `ItemSoldData` | **Sends, not confirmed** |
| 0x4A | `REPAIR_ALL` | 4 | yes |  |  |  |
| 0x4B | `REPAIR` | 6 | yes |  |  |  |
| 0x4C | `RENEW` |  | no |  |  |  |
| 0x4D | `SPEND_MONEY` | 4 | yes |  |  |  |
| 0x4E | `GAIN_MONEY_IN_TRADE` | 4 | yes |  |  |  |
| 0x4F | `GAIN_ITEM_IN_TRADE` | 8 | yes |  |  |  |
| 0x50 | `GAIN_MONEY_AFTER_TRADE` | 4 | yes |  |  |  |
| 0x51 | `GAIN_ITEM_AFTER_TRADE` | 18 | yes |  |  |  |
| 0x52 | `GET_OWN_MONEY` | 16 | yes | yes | `MoneyData` | **Sends** |
| 0x53 | `ATTACK_ONCE` | 1 | yes | yes | `AttackMadeData` | **Sends** |
| 0x54 | `HOST_START_ATTACK` | 7 | yes | yes | `AttackStartedData` | **Sends** |
| 0x55 | `OBJECT_CAST_SKILL` | 15 | yes | yes | `SkillCastData` | **Sends** |
| 0x56 | `SKILL_INTERRUPTED` | 4 | yes |  | `SkillInterruptedData` | **Sends, not confirmed** |
| 0x57 | `SELF_SKILL_INTERRUPTED` | 1 | yes |  | `OwnSkillInterruptedData` | **Sends, not confirmed** |
| 0x58 | `SKILL_PERFORM` | varies | yes | yes | `OwnSkillCompletedData` | **Sends** |
| 0x59 | `OBJECT_BE_ATTACKED` |  | no |  |  |  |
| 0x5A | `SKILL_DATA` | varies | yes | yes | `SkillsData` | **Sends** |
| 0x5B | `HOST_USE_ITEM` | 8 | yes | yes | `ItemUsedData` | **Sends** |
| 0x5C | `EMBED_ITEM` | 2 | yes |  |  |  |
| 0x5D | `CLEAR_TESSERA` | 6 | yes |  |  |  |
| 0x5E | `COST_SKILL_POINT` | 4 | yes | yes | `SpiritSpentData` | **Sends** |
| 0x5F | `LEARN_SKILL` | 8 | yes | yes | `SkillLearnedData` | **Sends** |
| 0x60 | `OBJECT_TAKEOFF` | 4 | yes | yes | `FlightStartedData` | **Sends** |
| 0x61 | `OBJECT_LANDING` | 4 | yes | yes | `FlightEndedData` | **Sends** |
| 0x62 | `FLYSWORD_TIME` | 6 | yes |  |  |  |
| 0x63 | `HOST_OBTAIN_ITEM` | 23 | yes |  |  |  |
| 0x64 | `PRODUCE_START` | 8 | yes |  |  |  |
| 0x65 | `PRODUCE_ONCE` | 14 | yes |  |  |  |
| 0x66 | `PRODUCE_END` | varies | yes |  |  |  |
| 0x67 | `DECOMPOSE_START` | 6 | yes |  |  |  |
| 0x68 | `DECOMPOSE_END` | varies | yes |  |  |  |
| 0x69 | `TASK_DATA` | varies | yes | yes | `QuestsData` | **Sends** |
| 0x6A | `TASK_VAR_DATA` | varies | yes | yes | `QuestChangedData` | **Sends** |
| 0x6B | `OBJECT_START_USE` | 10 | yes |  |  |  |
| 0x6C | `OBJECT_CANCEL_USE` | 4 | yes |  |  |  |
| 0x6D | `OBJECT_USE_ITEM` | 8 | yes |  |  |  |
| 0x6E | `OBJECT_START_USE_T` | 14 | yes |  |  |  |
| 0x6F | `OBJECT_SIT_DOWN` | 4 | yes | yes | `CharacterSatDownData` | **Sends** |
| 0x70 | `OBJECT_STAND_UP` | 4 | yes | yes | `CharacterStoodUpData` | **Sends** |
| 0x71 | `OBJECT_DO_EMOTE` | 6 | yes | yes | `EmoteData` | **Sends, not confirmed** |
| 0x72 | `SERVER_TIME` | 12 | yes | yes | `ServerTimeData` | **Sends** |
| 0x73 | `OBJECT_ROOT` | 16 | yes |  |  |  |
| 0x74 | `HOST_DISPEL_ROOT` | 1 | yes |  |  |  |
| 0x75 | `INVADER_RISE` | 4 | yes |  |  |  |
| 0x76 | `PARIAH_RISE` | 5 | yes |  |  |  |
| 0x77 | `INVADER_FADE` | 4 | yes |  |  |  |
| 0x78 | `OBJECT_ATTACK_RESULT` | 21 | yes |  |  |  |
| 0x79 | `BE_HURT` | 13 | yes |  |  |  |
| 0x7A | `HURT_RESULT` | 12 | yes | yes | `EffectDamageData` | **Sends** |
| 0x7B | `HOST_STOP_SKILL` | varies | yes | yes | `OwnSkillFinishedData` | **Sends** |
| 0x7C | `UPDATE_EXT_STATE` | 40 | yes | yes | `VisibleEffectsData` | **Sends** |
| 0x7D | `ICON_STATE_NOTIFY` | varies | yes | yes | `BuffsData` | **Sends** |
| 0x7E | `PLAYER_GATHER_START` | 9 | yes |  |  |  |
| 0x7F | `PLAYER_GATHER_STOP` | 4 | yes |  |  |  |
| 0x80 | `TRASHBOX_PWD_CHANGED` | 1 | yes |  |  |  |
| 0x81 | `TRASHBOX_PWD_STATE` | 1 | yes | yes | `StoragePasswordData` | **Sends, always empty, not confirmed** |
| 0x82 | `TRASHBOX_OPEN` | 7 | yes |  |  |  |
| 0x83 | `TRASHBOX_CLOSE` | 1 | yes |  |  |  |
| 0x84 | `TRASHBOX_WEALTH` | 5 | yes |  |  |  |
| 0x85 | `EXG_TRASHBOX_ITEM` | 3 | yes |  |  |  |
| 0x86 | `MOVE_TRASHBOX_ITEM` | 7 | yes |  |  |  |
| 0x87 | `EXG_TRASHBOX_IVTR` | 3 | yes |  |  |  |
| 0x88 | `IVTR_ITEM_TO_TRASH` | 7 | yes |  |  |  |
| 0x89 | `TRASH_ITEM_TO_IVTR` | 7 | yes |  |  |  |
| 0x8A | `EXG_TRASH_MONEY` | 9 | yes |  |  |  |
| 0x8B | `ENCHANT_RESULT` | 19 | yes | yes | `SupportResultData` | **Sends** |
| 0x8C | `HOST_NOTIFY_ROOT` | 13 | yes |  |  |  |
| 0x8D | `OBJECT_DO_ACTION` | 5 | yes | yes | `CharacterActionData` | **Ready, not used yet** |
| 0x8E | `HOST_SKILL_ATTACK_RESULT` | 22 | yes | yes | `SkillResultData` | **Sends** |
| 0x8F | `OBJECT_SKILL_ATTACK_RESULT` | 26 | yes | yes | `SkillHitSeenData` | **Sends, not confirmed** |
| 0x90 | `HOST_SKILL_ATTACKED` | 23 | yes | yes | `OwnSkillDamageData` | **Sends** |
| 0x91 | `PLAYER_SET_ADV_DATA` | 12 | yes |  |  |  |
| 0x92 | `PLAYER_CLR_ADV_DATA` | 4 | yes |  |  |  |
| 0x93 | `PLAYER_IN_TEAM` | 5 | yes | yes | `TeamStateData` | **Ready, not used yet** |
| 0x94 | `TEAM_ASK_TO_JOIN` | 4 | yes |  |  |  |
| 0x95 | `OBJECT_EMOTE_RESTORE` | 6 | yes |  |  |  |
| 0x96 | `CON_EMOTE_REQUEST` | 6 | yes |  |  |  |
| 0x97 | `DO_CONCURRENT_EMOTE` | 10 | yes |  |  |  |
| 0x98 | `MATTER_PICKUP` | 8 | yes | yes | `ItemTakenData` | **Sends, not confirmed** |
| 0x99 | `MAFIA_INFO_NOTIFY` | 17 | yes |  |  |  |
| 0x9A | `MAFIA_TRADE_START` | varies | yes |  |  |  |
| 0x9B | `MAFIA_TRADE_END` | varies | yes |  |  |  |
| 0x9C | `TASK_DELIVER_ITEM` | 18 | yes | yes | `QuestItemReceivedData` | **Sends** |
| 0x9D | `TASK_DELIVER_REP` | 8 | yes | yes | `ReputationGainedData` | **Sends, not confirmed** |
| 0x9E | `TASK_DELIVER_EXP` | 8 | yes | yes | `QuestExperienceData` | **Sends** |
| 0x9F | `TASK_DELIVER_MONEY` | 12 | yes | yes | `QuestMoneyData` | **Sends** |
| 0xA0 | `TASK_DELIVER_LEVEL2` | 8 | yes | yes | `QuestCultivationData` | **Sends, not confirmed** |
| 0xA1 | `HOST_REPUTATION` | 4 | yes | yes | `ReputationData` | **Sends, not confirmed** |
| 0xA2 | `ITEM_IDENTIFY` | 2 | yes |  |  |  |
| 0xA3 | `PLAYER_CHGSHAPE` | 9 | yes |  |  |  |
| 0xA4 | `ENTER_SANCTUARY` | 4 | yes | yes | `SafeZoneEnteredData` | **Ready, not used yet** |
| 0xA5 | `LEAVE_SANCTUARY` | 4 | yes | yes | `SafeZoneLeftData` | **Sends** |
| 0xA6 | `PLAYER_OPEN_BOOTH` | varies | yes |  |  |  |
| 0xA7 | `SELF_OPEN_BOOTH` | varies | yes |  |  |  |
| 0xA8 | `PLAYER_CLOSE_BOOTH` | 4 | yes |  |  |  |
| 0xA9 | `PLAYER_BOOTH_INFO` | varies | yes |  |  |  |
| 0xAA | `BOOTH_TRADE_SUCCESS` | 4 | yes |  |  |  |
| 0xAB | `BOOTH_NAME` | varies | yes | yes | `StallNameData` | **Ready, not used yet** |
| 0xAC | `PLAYER_START_TRAVEL` | 5 | yes |  |  |  |
| 0xAD | `HOST_START_TRAVEL` | 21 | yes |  |  |  |
| 0xAE | `PLAYER_END_TRAVEL` | 5 | yes |  |  |  |
| 0xAF | `GM_INVINCIBLE` | 1 | yes |  |  |  |
| 0xB0 | `GM_INVISIBLE` | 1 | yes |  |  |  |
| 0xB1 | `HOST_CORRECT_POS` | 14 | yes | yes | `PositionCorrectedData` | **Sends, not confirmed** |
| 0xB2 | `OBJECT_CAST_INSTANT_SKILL` | 13 | yes | yes | `InstantSkillCastData` | **Sends** |
| 0xB3 | `ACTIVATE_WAYPOINT` | 2 | yes |  |  |  |
| 0xB4 | `WAYPOINT_LIST` | varies | yes | yes | `TeleportPointsData` | **Sends** |
| 0xB5 | `UNFREEZE_IVTR_SLOT` | 3 | yes | yes | `SlotUnlockedData` | **Sends** |
| 0xB6 | `TEAM_INVITE_TIMEOUT` | 4 | no |  |  |  |
| 0xB7 | `PLAYER_ENABLE_PVP` | 5 | yes | yes | `PvpEnabledData` | **Ready, not used yet** |
| 0xB8 | `PLAYER_DISABLE_PVP` | 5 | yes | yes | `PvpDisabledData` | **Sends, always empty, not confirmed** |
| 0xB9 | `HOST_PVP_COOLDOWN` | 8 | yes | yes | `PvpCooldownData` | **Sends, always empty, not confirmed** |
| 0xBA | `COOLTIME_DATA` | varies | yes | yes | `CooldownsData` | **Sends, always empty, not confirmed** |
| 0xBB | `SKILL_ABILITY` | 8 | yes |  |  |  |
| 0xBC | `OPEN_BOOTH_TEST` | varies | yes |  |  |  |
| 0xBD | `BREATH_DATA` | 8 | yes |  |  |  |
| 0xBE | `HOST_STOP_DIVE` | varies | yes |  |  |  |
| 0xBF | `BOOTH_SELL_ITEM` | 14 | yes |  |  |  |
| 0xC0 | `PLAYER_ENABLE_FASHION` | 6 | yes |  |  |  |
| 0xC1 | `HOST_ENABLE_FREEPVP` | 1 | yes |  |  |  |
| 0xC2 | `INVALID_OBJECT` | 4 | yes |  |  |  |
| 0xC3 | `PLAYER_ENABLE_EFFECT` | 6 | yes |  |  |  |
| 0xC4 | `PLAYER_DISABLE_EFFECT` | 6 | yes |  |  |  |
| 0xC5 | `REVIVAL_INQUIRE` | 4 | yes |  |  |  |
| 0xC6 | `SET_COOLDOWN` | 8 | yes | yes | `CooldownData` | **Sends** |
| 0xC7 | `CHANGE_TEAM_LEADER` | 8 | yes |  |  |  |
| 0xC8 | `EXIT_INSTANCE` | 9 | yes |  |  |  |
| 0xC9 | `CHANGE_FACE_START` | 2 | yes |  |  |  |
| 0xCA | `CHANGE_FACE_END` | 2 | yes |  |  |  |
| 0xCB | `PLAYER_CHG_FACE` | 6 | yes |  |  |  |
| 0xCC | `OBJECT_CAST_POS_SKILL` | 27 | yes |  |  |  |
| 0xCD | `SET_MOVE_STAMP` | 2 | yes |  |  |  |
| 0xCE | `INST_DATA_CHECKOUT` | 24 | yes | yes | `MapFilesData` | **Ready, not used yet** |
| 0xCF | `HOST_RUSH_FLY` | 1 | yes |  |  |  |
| 0xD0 | `TRASHBOX_SIZE` | 6 | yes | yes | `StorageSizeData` | **Sends, always empty, not confirmed** |
| 0xD1 | `NPC_DIED2` | 8 | yes |  |  |  |
| 0xD2 | `PRODUCE_NULL` | 4 | yes |  |  |  |
| 0xD3 | `PVP_COMBAT` | 5 | yes |  |  |  |
| 0xD4 | `DOUBLE_EXP_TIME` | 8 | yes | yes | `DoubleExperienceData` | **Sends, always empty, not confirmed** |
| 0xD5 | `AVAILABLE_DOUBLE_EXP_TIME` | 4 | yes | yes | `DoubleExperienceLeftData` | **Sends, always empty, not confirmed** |
| 0xD6 | `DUEL_RECV_REQUEST` | 4 | yes |  |  |  |
| 0xD7 | `DUEL_REJECT_REQUEST` | 8 | yes |  |  |  |
| 0xD8 | `DUEL_PREPARE` | 8 | yes |  |  |  |
| 0xD9 | `DUEL_CANCEL` | 4 | yes |  |  |  |
| 0xDA | `HOST_DUEL_START` | 4 | yes |  |  |  |
| 0xDB | `DUEL_STOP` | 4 | yes |  |  |  |
| 0xDC | `DUEL_RESULT` | 9 | yes |  |  |  |
| 0xDD | `PLAYER_BIND_REQUEST` | 8 | yes |  |  |  |
| 0xDE | `PLAYER_BIND_INVITE` | 8 | yes |  |  |  |
| 0xDF | `PLAYER_BIND_REQUEST_REPLY` | 12 | yes |  |  |  |
| 0xE0 | `PLAYER_BIND_INVITE_REPLY` | 12 | yes |  |  |  |
| 0xE1 | `PLAYER_BIND_START` | 44 | yes |  |  |  |
| 0xE2 | `PLAYER_BIND_STOP` | 4 | yes |  |  |  |
| 0xE3 | `PLAYER_MOUNTING` | 10 | yes | yes | `MountedData` | **Sends** |
| 0xE4 | `PLAYER_EQUIP_DETAIL` | varies | yes | yes | `InspectedCharacterData` | **Sends, not confirmed** |
| 0xE5 | `PLAYER_DUEL_START` | 4 | yes |  |  |  |
| 0xE6 | `PARIAH_TIME` | 4 | yes |  |  |  |
| 0xE7 | `GAIN_PET` | 196 | yes | yes | `PetAddedData` | **Sends** |
| 0xE8 | `FREE_PET` | 8 | yes |  | `PetRemovedData` | **Sends** |
| 0xE9 | `SUMMON_PET` | 16 | yes | yes | `PetSummonedData` | **Sends** |
| 0xEA | `RECALL_PET` | 9 | yes | yes | `PetRecalledData` | **Sends** |
| 0xEB | `PLAYER_START_PET_OP` | 16 | yes | yes | `PetSummoningData` | **Sends** |
| 0xEC | `PLAYER_STOP_PET_OP` | varies | yes | yes | `PetActionEndedData` | **Sends** |
| 0xED | `PET_RECEIVE_EXP` | 12 | yes |  |  |  |
| 0xEE | `PET_LEVELUP` | 16 | yes |  |  |  |
| 0xEF | `PET_ROOM` | varies | yes | yes | `PetsData` | **Sends** |
| 0xF0 | `PET_ROOM_CAPACITY` | 4 | yes | yes | `PetCapacityData` | **Sends** |
| 0xF1 | `PET_HONOR_POINT` | 8 | yes |  |  |  |
| 0xF2 | `PET_HUNGER_GAUGE` | 8 | yes |  |  |  |
| 0xF3 | `HOST_ENTER_BATTLE` | 12 | yes |  |  |  |
| 0xF4 | `TANK_LEADER_NOTIFY` | 8 | yes |  |  |  |
| 0xF5 | `BATTLE_RESULT` | 4 | yes |  |  |  |
| 0xF6 | `BATTLE_SCORE` | 16 | yes |  |  |  |
| 0xF7 | `PET_DEAD` | 4 | yes |  |  |  |
| 0xF8 | `PET_REVIVE` | 8 | yes |  |  |  |
| 0xF9 | `PET_HP_NOTIFY` | 24 | yes |  |  |  |
| 0xFA | `PET_AI_STATE` | 2 | yes |  |  |  |
| 0xFB | `REFINE_RESULT` | 4 | yes |  |  |  |
| 0xFC | `PET_SET_COOLDOWN` | 12 | yes |  |  |  |
| 0xFD | `PLAYER_CASH` | 4 | yes | yes | `CashData` | **Sends, always empty, not confirmed** |
| 0xFE | `PLAYER_BIND_SUCCESS` | 6 | yes |  |  |  |
| 0xFF | `CHANGE_IVTR_SIZE` | 4 | yes |  |  |  |
| 0x100 | `PVP_MODE` | 1 | yes | yes | `PvpModeData` | **Sends, always empty, not confirmed** |
| 0x101 | `PLAYER_WALLOW_INFO` | 18 | yes |  |  |  |
| 0x102 | `PLAYER_USE_ITEM_WITH_ARG` | varies | yes |  |  |  |
| 0x103 | `OBJECT_USE_ITEM_WITH_ARG` | varies | yes |  |  |  |
| 0x104 | `PLAYER_CHANGE_SPOUSE` | 8 | yes |  |  |  |
| 0x105 | `NOTIFY_SAFE_LOCK` | 10 | yes | yes | `SafeLockData` | **Ready, not used yet** |
| 0x106 | `ELF_VIGOR` | 12 | yes | yes | `GenieEnergyData` | **Sends** |
| 0x107 | `ELF_ENHANCE` | 8 | yes | yes | `GenieEnhancementData` | **Sends, always empty, not confirmed** |
| 0x108 | `ELF_STAMINA` | 4 | yes | yes | `GenieStaminaData` | **Ready, not used yet** |
| 0x109 | `ELF_CMD_RESULT` | 16 | yes | yes | `GenieLevelUpData` | **Sends** |
| 0x10A | `COMMON_DATA_NOTIFY` | varies | yes |  |  |  |
| 0x10B | `COMMON_DATA_LIST` | varies | yes | yes | `MapValuesData` | **Sends, always empty, not confirmed** |
| 0x10C | `ELF_REFINE_ACTIVATE` | 5 | yes |  |  |  |
| 0x10D | `CAST_ELF_SKILL` | 13 | yes | yes | `GenieSkillCastData` | **Ready, not used yet** |
| 0x10E | `MALL_ITEM_PRICE` | varies | yes | yes | `CashShopPricesData` | **Sends, always empty, not confirmed** |
| 0x10F | `MALL_ITEM_BUY_FAILED` | 3 | yes |  |  |  |
| 0x110 | `GOBLIN_LEVEL_UP` | 4 | yes | yes | `GenieLevelUpSeenData` | **Sends, not confirmed** |
| 0x111 | `PLAYER_PROPERTY` | 128 | yes |  |  |  |
| 0x112 | `PLAYER_CAST_RUNE_SKILL` | 15 | yes |  |  |  |
| 0x113 | `PLAYER_CAST_RUNE_INSTANT_SKILL` | 13 | yes |  |  |  |
| 0x114 | `PLAYER_EQUIP_TRASHBOX_ITEM` | 3 | yes |  |  |  |
| 0x115 | `SECURITY_PASSWD_CHECKED` | varies | yes | yes | `StoragePasswordAcceptedData` | **Sends** |
| 0x116 | `OBJECT_INVISIBLE` | 8 | yes |  |  |  |
| 0x117 | `PLAYER_HP_STEAL` | 8 | yes |  |  |  |
| 0x118 | `PLAYER_DIVIDEND` | 4 | yes | yes | `DividendData` | **Sends, always empty, not confirmed** |
| 0x119 | `DIVIDEND_MALL_ITEM_PRICE` | varies | yes |  |  |  |
| 0x11A | `DIVIDEND_MALL_ITEM_BUY_FAILED` | 3 | yes |  |  |  |
| 0x11B | `ELF_EXP` | 4 | yes | yes | `GenieExperienceData` | **Sends** |
| 0x11C | `PUBLIC_QUEST_INFO` | 20 | yes |  |  |  |
| 0x11D | `PUBLIC_QUEST_RANKS` | varies | yes |  |  |  |
| 0x11E | `MULTI_EXP_INFO` | 8 | yes | yes | `MultipleExperienceData` | **Sends, always empty, not confirmed** |
| 0x11F | `CHANGE_MULTI_EXP_STATE` | 17 | yes | yes | `MultipleExperienceStateData` | **Sends, always empty, not confirmed** |
| 0x120 | `WORLD_LIFE_TIME` | 8 | yes | yes | `MapEndData` | **Sends, not confirmed** |
| 0x121 | `WEDDING_BOOK_LIST` | varies | yes |  |  |  |
| 0x122 | `WEDDING_BOOK_SUCCESS` | 4 | yes |  |  |  |
| 0x123 | `CALC_NETWORK_DELAY_RE` | 4 | yes | yes | `PingData` | **Sends** |
| 0x124 | `PLAYER_KNOCKBACK` | 24 | yes |  |  |  |
| 0x125 | `SUMMON_PLANT_PET` | 12 | yes |  |  |  |
| 0x126 | `PLANT_PET_DISAPPEAR` | 5 | yes |  |  |  |
| 0x127 | `PLANT_PET_HP_NOTIFY` | 24 | yes |  |  |  |
| 0x128 | `PET_PROPERTY` | 172 | yes |  |  |  |
| 0x129 | `FACTION_CONTRIB_NOTIFY` | 12 | yes |  |  |  |
| 0x12A | `FACTION_FORTRESS_INFO` | varies | yes |  |  |  |
| 0x12B | `ENTER_FACTIONFORTRESS` | 12 | yes |  |  |  |
| 0x12C | `FACTION_RELATION_NOTIFY` | varies | yes | yes | `FactionRelationsData` | **Sends, always empty, not confirmed** |
| 0x12D | `PLAYER_EQUIP_DISABLED` | 12 | yes |  |  |  |
| 0x12E | `PLAYER_SPEC_ITEM_LIST` | varies | yes |  |  |  |
| 0x12F | `OBJECT_START_PLAY_ACTION` | varies | yes | yes | `AnimationStartedData` | **Sends, not confirmed** |
| 0x130 | `OBJECT_STOP_PLAY_ACTION` | 4 | yes | yes | `AnimationStoppedData` | **Sends, not confirmed** |
| 0x131 | `CONGREGATE_REQUEST` | 9 | yes |  |  |  |
| 0x132 | `REJECT_CONGREGATE` | 5 | yes |  |  |  |
| 0x133 | `CONGREGATE_START` | 9 | yes |  |  |  |
| 0x134 | `CANCEL_CONGREGATE` | 5 | yes |  |  |  |
| 0x135 | `ENGRAVE_START` | 8 | yes |  |  |  |
| 0x136 | `ENGRAVE_END` | varies | yes |  |  |  |
| 0x137 | `ENGRAVE_RESULT` | 4 | yes |  |  |  |
| 0x138 | `DPS_DPH_RANK` | varies | yes |  |  |  |
| 0x139 | `ADDONREGEN_START` | 8 | yes |  |  |  |
| 0x13A | `ADDONREGEN_END` | varies | yes |  |  |  |
| 0x13B | `ADDONREGEN_RESULT` | 4 | yes |  |  |  |
| 0x13C | `INVISIBLE_OBJ_LIST` | varies | yes |  |  |  |
| 0x13D | `SET_PLAYER_LIMIT` | 5 | yes |  |  |  |
| 0x13E | `PLAYER_TELEPORT` | 19 | yes |  |  |  |
| 0x13F | `OBJECT_FORBID_BE_SELECTED` | 5 | yes |  |  |  |
| 0x140 | `PLAYER_INVENTORY_DETAIL` | varies | yes |  |  |  |
| 0x141 | `PLAYER_FORCE_DATA` | varies | yes | yes | `ForcesData` | **Sends, always empty, not confirmed** |
| 0x142 | `PLAYER_FORCE_CHANGED` | 8 | yes |  |  |  |
| 0x143 | `PLAYER_FORCE_DATA_UPDATE` | 12 | yes |  |  |  |
| 0x144 | `FORCE_GLOBAL_DATA` | varies | yes |  |  |  |
| 0x145 | `ADD_MULTIOBJECT_EFFECT` | 9 | yes |  |  |  |
| 0x146 | `REMOVE_MULTIOBJECT_EFFECT` | 9 | yes |  |  |  |
| 0x147 | `ENTER_WEDDING_SCENE` | 8 | yes |  |  |  |
| 0x148 | `PRODUCE4_ITEM_INFO` | varies | yes |  |  |  |
| 0x149 | `ONLINE_AWARD_DATA` | varies | yes | yes | `OnlineRewardsData` | **Sends, always empty, not confirmed** |
| 0x14A | `TOGGLE_ONLINE_AWARD` | 5 | yes |  |  |  |
| 0x14B | `PLAYER_PROFIT_TIME` | 10 | yes | yes | `ProfitTimeData` | **Sends, always empty, not confirmed** |
| 0x14C | `ENTER_NONPENALTY_PVP_STATE` | 1 | yes |  |  |  |
| 0x14D | `SELF_COUNTRY_NOTIFY` | 4 | yes | yes | `CountryData` | **Sends, always empty, not confirmed** |
| 0x14E | `PLAYER_COUNTRY_CHANGED` | 8 | yes |  |  |  |
| 0x14F | `ENTER_COUNTRYBATTLE` | 20 | yes |  |  |  |
| 0x150 | `COUNTRYBATTLE_RESULT` | 4 | yes |  |  |  |
| 0x151 | `COUNTRYBATTLE_SCORE` | 16 | yes |  |  |  |
| 0x152 | `COUNTRYBATTLE_RESURRECT_REST_TIMES` | 4 | yes |  |  |  |
| 0x153 | `COUNTRYBATTLE_FLAG_CARRIER_NOTIFY` | 17 | yes |  |  |  |
| 0x154 | `COUNTRYBATTLE_BECAME_FLAG_CARRIER` | 1 | yes |  |  |  |
| 0x155 | `COUNTRYBATTLE_PERSONAL_SCORE` | 24 | yes |  |  |  |
| 0x156 | `COUNTRYBATTLE_FLAG_MSG_NOTIFY` | 5 | yes |  |  |  |
| 0x157 | `DEFENSE_RUNE_ENABLED` | 2 | yes |  |  |  |
| 0x158 | `COUNTRYBATTLE_INFO` | 8 | yes |  |  |  |
| 0x159 | `SET_PROFIT_TIME` | 1 | yes |  |  |  |
| 0x15A | `CASH_MONEY_EXCHG_RATE` | 5 | yes | yes | `CashExchangeRateData` | **Sends, always empty, not confirmed** |
| 0x15B | `PET_REBUILD_INHERIT_START` | 8 | yes |  |  |  |
| 0x15C | `PET_REBUILD_INHERIT_INFO` | 32 | yes |  |  |  |
| 0x15D | `PET_REBUILD_INHERIT_END` | 4 | yes |  |  |  |
| 0x15E | `PET_EVOLUTION_DONE` | 4 | yes |  |  |  |
| 0x15F | `PET_REBUILD_NATURE_START` | 8 | yes |  |  |  |
| 0x160 | `PET_REBUILD_NATURE_INFO` | 16 | yes |  |  |  |
| 0x161 | `PET_REBUILD_NATURE_END` | 4 | yes |  |  |  |
| 0x162 | `EQUIP_ADDON_UPDATE_NOTIFY` | 11 | yes |  |  |  |
| 0x163 | `SELF_KING_NOTIFY` | 5 | yes | yes | `KingData` | **Sends, always empty, not confirmed** |
| 0x164 | `PLAYER_KING_CHANGED` | 5 | yes |  |  |  |
| 0x165 | `MERIDIANS_NOTIFY` | 36 | yes | yes | `MeridiansData` | **Sends, always empty, not confirmed** |
| 0x166 | `MERIDIANS_RESULT` | 8 | yes |  |  |  |
| 0x167 | `COUNTRYBATTLE_STRONGHOND_STATE_NOTIFY` | varies | yes |  |  |  |
| 0x168 | `QUERY_TOUCH_POINT` | 20 | yes |  |  |  |
| 0x169 | `SPEND_TOUCH_POINT` | 32 | yes |  |  |  |
| 0x16A | `TOTAL_RECHARGE` | 8 | yes |  |  |  |
| 0x16B | `QUERY_TITLE_RE` | varies | yes | yes | `TitlesData` | **Sends, always empty, not confirmed** |
| 0x16C | `CHANGE_CURR_TITLE_RE` | 6 | yes |  |  |  |
| 0x16D | `MODIFY_TITLE_NOFIFY` | 7 | yes |  |  |  |
| 0x16E | `REFRESH_SIGNIN` | 18 | yes | yes | `DailyGiftData` | **Sends, always empty, not confirmed** |
| 0x16F | `PARALLEL_WORLD_INFO` | varies | yes | yes | `ParallelWorldsData` | **Sends, always empty, not confirmed** |
| 0x170 | `PLAYER_REINCARNATION` | 8 | yes |  |  |  |
| 0x171 | `REINCARNATION_TOME_INFO` | varies | yes | yes | `ReincarnationBookData` | **Sends, always empty, not confirmed** |
| 0x172 | `ACTIVATE_REINCARNATION_TOME` | 1 | yes |  |  |  |
| 0x173 | `UNIQUE_DATA_NOTIFY` | varies | yes | yes | `WorldValuesData` | **Sends** |
| 0x174 | `USE_GIFTCARD_RESULT` | 32 | yes |  |  |  |
| 0x175 | `REALM_EXP` | 12 | yes | yes | `RealmData` | **Sends, always empty, not confirmed** |
| 0x176 | `REALM_LEVEL` | 5 | yes |  |  |  |
| 0x177 | `ENTER_TRICKBATTLE` | 12 | yes |  |  |  |
| 0x178 | `TRICKBATTLE_PERSONAL_SCORE` | 16 | yes |  |  |  |
| 0x179 | `TRICKBATTLE_CHARIOT_INFO` | 8 | yes |  |  |  |
| 0x17A | `PLAYER_LEADERSHIP` | 8 | yes | yes | `LeadershipData` | **Sends, always empty, not confirmed** |
| 0x17B | `GENERALCARD_COLLECTION_DATA` | varies | yes | yes | `CardCollectionData` | **Sends, always empty, not confirmed** |
| 0x17C | `ADD_GENERALCARD_COLLECTION` | 4 | yes |  |  |  |
| 0x17D | `REFRESH_MONSTERSPIRIT_LEVEL` | varies | yes | yes | `MonsterSpiritsData` | **Sends, always empty, not confirmed** |
| 0x17E | `MINE_GATHERED` | 12 | yes |  |  |  |
| 0x17F | `PLAYER_IN_OUT_BATTLE` | 5 | yes | yes | `CharacterFightingData` | **Sends, not confirmed** |
| 0x180 | `PLAYER_QUERY_CHARIOTS` | varies | yes |  |  |  |
| 0x181 | `COUNTRYBATTLE_LIVE_SHOW_RESULT` | varies | yes |  |  |  |
| 0x182 | `RANDOM_MALL_SHOPPING_RES` | 25 | yes |  |  |  |
| 0x183 | `FACTION_PVP_MASK_MODIFY` | 5 | yes |  |  |  |
| 0x184 | `PLAYER_WORLD_CONTRIBUTION` | varies | yes | yes | `WorldContributionData` | **Sends, always empty, not confirmed** |
| 0x185 | `RANDOM_MAP_ORDER` | varies | yes |  |  |  |
| 0x186 | `SCENE_SERVICE_NPC_LIST` | varies | yes | yes | `ServiceNpcsData` | **Sends, not confirmed** |
| 0x187 | `NPC_VISIBLE_TID_NOTIFY` | 8 | yes |  |  |  |
| 0x188 | `CLIENT_SCREEN_EFFECT` | 12 | yes |  |  |  |
| 0x189 | `EQUIP_CAN_INHERIT_ADDONS` | varies | yes |  |  |  |
| 0x18A | `COMBO_SKILL_PREPARE` | 20 | yes |  |  |  |
| 0x18B | `INSTANCE_REENTER_NOTIFY` | 8 | yes |  |  |  |
| 0x18C | `PRAY_DISTANCE_CHANGE` | 4 | yes |  |  |  |
| 0x18D | `ASTROLABE_INFO_NOTIFY` | 5 | yes | yes | `AstrolabeData` | **Sends, always empty, not confirmed** |
| 0x18E | `ASTROLABE_OPT_RESULT` | 20 | yes |  |  |  |
| 0x18F | `SOLO_TOWER_CHALLENGE_AWARD_NOTIFY` | varies | yes | yes | `SoloTowerData` | **Sends, always empty, not confirmed** |
| 0x190 | `SOLO_TOWER_CHALLENGE_OPT_RESULT` | 20 | yes |  |  |  |
| 0x191 | `SOLO_TOWER_CHALLENGE_CHALLENGING_STATE_NOTIFY` | 5 | yes |  |  |  |
| 0x192 | `SOLO_TOWER_CHALLENGE_BUFF_INFO_NOTIFY` | varies | yes |  |  |  |
| 0x193 | `SELF_FIGHT_SCORE_RESULT` | 28 | yes |  |  |  |
| 0x194 | `MNFACTION_RESOURCE_POINT_SCORE_INFO` | 8 | yes |  |  |  |
| 0x195 | `MNFACTION_PLAYER_COUNT_INFO` | 8 | yes |  |  |  |
| 0x196 | `MNFACTION_RESULT` | 4 | yes |  |  |  |
| 0x197 | `MNFACTION_RESOURCE_TOWER_STATE_INFO` | varies | yes |  |  |  |
| 0x198 | `MNFACTION_SWITCH_TOWER_STATE_INFO` | varies | yes |  |  |  |
| 0x199 | `MNFACTION_TRANSMIT_POS_STATE_INFO` | varies | yes |  |  |  |
| 0x19A | `MNFACTION_RESOURCE_POINT_STATE_INFO` | 8 | yes |  |  |  |
| 0x19B | `MNFACTION_PLAYER_FACTION_INFO` | 8 | yes |  |  |  |
| 0x19C | `MNFACTION_BATTLE_ALREADY_START_TIME` | 4 | yes |  |  |  |
| 0x19D | `MNFACTION_BATTLE_KILL_PLAYER_COUNT` | 8 | yes |  |  |  |
| 0x19E | `MNFACTION_BATTLE_SHUT` | 8 | yes |  |  |  |
| 0x19F | `MNFACTION_PLAYER_POS_INFO` | varies | yes |  |  |  |
| 0x1A0 | `FIX_POSITION_TRANSMIT_ADD_POSITION` | 52 | yes |  |  |  |
| 0x1A1 | `FIX_POSITION_TRANSMIT_DEL_POSITION` | 4 | yes |  |  |  |
| 0x1A2 | `FIX_POSITION_TRANSMIT_RENAME` | 36 | yes |  |  |  |
| 0x1A3 | `FIX_POSITION_TRANSMIT_ENERGY_INFO` | 5 | yes | yes | `SavedPlacesEnergyData` | **Sends, always empty, not confirmed** |
| 0x1A4 | `FIX_POSITION_TRANSMIT_ALL_INFO` | varies | yes | yes | `SavedPlacesData` | **Sends, always empty, not confirmed** |
| 0x1A5 | `VIP_CASH_MALL_ITEM_PRICE` | varies | yes | yes | `VipShopPricesData` | **Sends, always empty, not confirmed** |
| 0x1A6 | `VIP_CASH_MALL_ITEM_BUY_RESULT` | 4 | yes |  |  |  |
| 0x1A7 | `VIP_CASH_INFO_NOTIFY` | 8 | yes | yes | `VipData` | **Sends, always empty, not confirmed** |
| 0x1A8 | `SHOP_BUY_LIMIT_INFO_NOTIFY` | varies | yes | yes | `PurchaseLimitsData` | **Sends, always empty, not confirmed** |
| 0x1A9 | `LOCKUP_ENEMY_RESULT` | 20 | yes |  |  |  |
| 0x1AA | `CASH_RESURRECT_INFO` | 8 | yes |  |  |  |
| 0x1AB | `HOME_TASK_INFO` | 76 | yes | yes | `HomeQuestsData` | **Sends, always empty, not confirmed** |
| 0x1AC | `BODY_SCALE_NOTIFY` | 12 | yes |  |  |  |
| 0x1AD | `EXTRA_SOUL_INFO` | 8 | yes |  |  |  |
| 0x1AE | `RED_ENVELOP_CHANGE_NOTICE` | varies | yes |  |  |  |
| 0x1AF | `RED_ENVELOP_ERR_MESSAGE` | 4 | yes |  |  |  |
| 0x1B0 | `TRASHBOX_PASSWORD_VERTIFY_NOTICE` | 12 | yes | yes | `StoragePasswordTriesData` | **Sends, always empty, not confirmed** |
| 0x1B1 | `LOTTERY_TICKET_STORE_HOUSE_INFO` | varies | yes | yes | `LotteryStorageData` | **Sends, always empty, not confirmed** |
| 0x1B2 | `LOTTERY_TICKET_PRIZE_INFO` | varies | yes | yes | `LotteryPrizesData` | **Sends, always empty, not confirmed** |
| 0x1B3 | `LOTTERY_TICKET_SHUTDOWN_NOTICE` | varies | yes |  |  |  |
| 0x1B4 | `DYN_SKILL_INFO_NOTICE` | varies | yes |  |  |  |
| 0x1B5 | `HOME_NOTIFY_UNLOCK_PAPER` | 68 | yes |  |  |  |
| 0x1B6 | `PLAYER_KILLED_BY_PLAYER` | 4 | no |  |  |  |
| 0x1B7 | `PLAYER_ADDITION_TRASHBOX_INFO` | varies | yes | yes | `ExtraStoragesData` | **Sends, always empty, not confirmed** |
| 0x1B8 | `PLAYER_WORLD_SPEAK_INFO` | 9 | yes | yes | `WorldSpeechData` | **Sends, not confirmed** |
| 0x1B9 | `ARENA_TEAM_INVITE` | 8 | yes |  |  |  |
| 0x1BA | `ARENA_PLAYER_FACTION_INFO` | 92 | yes |  |  |  |
| 0x1BB | `ARENA_BATTLE_GROUND_INFO` | varies | yes |  |  |  |
| 0x1BC | `NOTIFY_RUNES_DATA` | 12 | yes | yes | `RunesStateData` | **Sends, always empty, not confirmed** |
| 0x1BD | `NOTIFY_RUNES_SKILL` | varies | yes | yes | `OwnRunesData` | **Sends, always empty, not confirmed** |
| 0x1BE | `ARENA_BATTLE_RESULT` | varies | yes |  |  |  |
| 0x1BF | `PLAYER_INFO_01` | 37 | yes |  |  |  |
| 0x1C0 | `OBJECT_STATE_NOTIFY00` | varies | yes |  |  |  |
| 0x1C1 | `ARENA_PERSONAL_MATCH_INFO` | varies | yes |  |  |  |
| 0x1C2 | `PLAYER_CARRIER_UP` | 12 | yes |  |  |  |
| 0x1C3 | `PLAYER_CARRIER_SELF_UP` | 32 | yes |  |  |  |
| 0x1C4 | `PLAYER_CARRIER_DOWN` | 8 | yes |  |  |  |
| 0x1C5 | `CARRIER_SYNC_INFO` | 24 | yes |  |  |  |
| 0x1C6 | `NOTIFY_RUNES_OPERATE` | 20 | yes |  |  |  |
| 0x1C7 | `CAROM_INFO_NOTICE` | 1 | yes | yes | `CaromData` | **Sends, always empty, not confirmed** |
| 0x1C8 | `CARRIER_OWNER_FACTION_CHANGE` | 12 | yes |  |  |  |
| 0x1C9 | `PLAYER_INFO_02` | 16 | yes |  |  |  |
| 0x1CA | `CARRIER_COMBINATION_CHANGE` | 16 | yes |  |  |  |
| 0x1CB | `SKILL_FRATURE_DYNC_INFO` | varies | yes |  |  |  |
| 0x1CC | `SET_CARRIER_COOLDOWN` | 8 | yes |  |  |  |
| 0x1CD | `CARRIER_SYNC_TIME` | 12 | yes |  |  |  |
| 0x1CE | `VOTE_BEGIN` | 8 | yes |  |  |  |
| 0x1CF | `VOTE_END` | 136 | yes |  |  |  |
| 0x1D0 | `PLAYER_FACTION_FIELD_BATTLE_MASK_NOTIFY` | 8 | yes |  |  |  |
| 0x1D1 | `KILL_OTHER_PLAYER` | 4 | yes |  |  |  |
| 0x1D2 | `LOAD_STATUS_NOTIFY` | 4 | yes |  |  |  |
| 0x1D3 | `FACTION_TEAM_MEMBER_COUNT_NOTIFY` | 3 | yes |  |  |  |
| 0x1D4 | `INSTANCE_STAGE_NOTIFY` | varies | yes |  |  |  |
| 0x1D5 | `FACTION_STOREHOUSE_ITEM_DETAIL` | varies | yes |  |  |  |
| 0x1D6 | `PARK_COMMON_RANK` | varies | yes |  |  |  |
| 0x1D7 | `COMMON_PARTY` | varies | yes |  |  |  |
| 0x1D8 | `DRUNK_DATA` | 8 | yes |  |  |  |
| 0x1D9 | `ROUND_RANK` | varies | yes |  |  |  |
| 0x1DA | `FACTION_FORTREST_FARM_INFO` | varies | yes |  |  |  |
| 0x1DB | `FACTION_PET_INFO` | 12 | yes |  |  |  |
| 0x1DC | `FACTION_LEAVE_PUNISH_INFO` | 4 | yes | yes | `FactionLeftData` | **Ready, not used yet** |
| 0x1DD | `PLAYER_SITDOWN_NOTIFY` | 4 | yes |  |  |  |
| 0x1DE | `FACTION_DROP_ITEM_NOTIFY` | varies | yes |  |  |  |
| 0x1DF | `FACTION_CROSSBATTLE_INFO` | varies | yes |  |  |  |
| 0x1E0 | `CARD_6S_ENHANCE_INFO` | 8 | yes | yes | `BestCardsData` | **Sends, always empty, not confirmed** |
| 0x1E1 | `FACTION_PET_ACTION` | 1 | yes |  |  |  |
| 0x1E2 | `FACTION_FOTRESS_KICK` | 2 | yes |  |  |  |
| 0x1E3 | `DRIFT_BOTTLE_NOTIFY` | varies | yes |  |  |  |
| 0x1E4 | `FACTION_FORTRESS_ENTER_NOTIFY` | 1 | yes |  |  |  |
| 0x1E5 | `FACTION_CROSSBATTLE_ENTER` | varies | yes |  |  |  |
| 0x1E6 | `SEND_GAME_LIVE_GIFT_NOTIFY` | 12 | yes |  |  |  |
| 0x1E7 | `BOSS_RUSH_REWARD` | 4 | yes | yes | `BossRushRewardsData` | **Sends, always empty, not confirmed** |
| 0x1E8 | `REGION_INTERFACE_BROADCAST` | 8 | yes |  |  |  |
| 0x1E9 | `BIBLE_REFINE_RESULT` | 4 | yes |  |  |  |
| 0x1EA | `BIBLE_REFINE_TRANS_RESULT` | 12 | yes |  |  |  |
| 0x1EB | `LDBATTLE_PLAYER_FACTION_INFO` | 88 | yes |  |  |  |
| 0x1EC | `LDBATTLE_SHOUT_AT_THE_CLIENT` | 12 | yes |  |  |  |
| 0x1ED | `LDBATTLE_GROUND_INFO` | varies | yes |  |  |  |
| 0x1EE | `LDBATTLE_RESULT` | 4 | yes |  |  |  |
| 0x1EF | `LDBATTLE_PLAYER_POS_INFO` | varies | yes |  |  |  |
| 0x1F0 | `MYSTIC_SHOP_BUY_RESULT` | 8 | yes |  |  |  |
| 0x1F1 | `ENGRAVE_NEW_PROP` | varies | yes |  |  |  |
| 0x1F2 | `APPRENTICE_APPLY_MASTER_NOTIFY` | 4 | yes |  |  |  |
| 0x1F3 | `MASTER_APPLY_APPRENTICE_NOTIFY` | 4 | yes |  |  |  |
| 0x1F4 | `MASTER_INFO_NOTIFY` | 6 | yes | yes | `MastersData` | **Sends, always empty, not confirmed** |
| 0x1F5 | `MASTER_APPRENTICE_BIND_NOTIFY` | 8 | yes |  |  |  |
| 0x1F6 | `MASTER_EQUIP_INFO_NOTIFY` | 8 | yes |  |  |  |
| 0x1F7 | `NOTITY_STORY_COLLECTION` | 32 | yes | yes | `StoriesData` | **Sends, always empty, not confirmed** |
| 0x1F8 | `TASK_EXTRA_DATA` | varies | yes | yes | `QuestStorageData` | **Sends, always empty, not confirmed** |
| 0x1F9 | `FLEXIBLE_COOLDOWN_DATA` | varies | yes | yes | `FlexibleCooldownsData` | **Sends, always empty, not confirmed** |
| 0x1FA | `SET_FLEXIBLE_COOLDOWN` | 16 | yes |  |  |  |
| 0x1FB | `EQUIP_SET_ADDON_CHOOSE_NOTICE` | 100 | yes | yes | `SetItemsData` | **Sends, not confirmed** |
| 0x1FC | `EQUIP_SET_ADDON_COLLECT_NOTICE` | varies | yes | yes | `SetBonusesData` | **Sends, always empty, not confirmed** |
| 0x1FD | `RECAST_SKILL` | 16 | yes |  |  |  |
| 0x1FE | `HORCRUX_NEW_PROP` | varies | yes |  |  |  |
| 0x1FF | `HORCRUS_SPIRIT_OP_RE` | varies | yes |  |  |  |
| 0x200 | `DAMAGE_TYPE_TRANSFER_NOTIFY` | 5 | yes |  |  |  |
| 0x201 | `SHIELD_ENERGY_NOTICE` | 4 | yes |  |  |  |
| 0x202 | `NOTIFY_FIRST_RECHARGE_GIFT` | 16 | yes | yes | `FirstPaymentGiftData` | **Sends, always empty, not confirmed** |
| 0x203 | `QUIZ_NOTIFY` | 20 | yes |  |  |  |
| 0x204 | `FAKE_NAME_NOTIFY` | 12 | yes |  |  |  |
| 0x205 | `RANDOM_MALL_SHOPPING_REBATE` | 20 | yes |  |  |  |
| 0x206 | `SELF_STOP_INDEPENDENT_SKILL` | varies | yes |  |  |  |
| 0x207 | `SPOUSE_PARADE_BOOK_SUCCESS` | 4 | yes |  |  |  |
| 0x208 | `SPOUSE_PARADE_BOOK_LIST` | varies | yes |  |  |  |
| 0x209 | `SPOUSE_LOVE_TREE_LIST` | varies | yes |  |  |  |
| 0x20A | `MONEY_CONVERSION_NOTIFY` | 4 | yes | yes | `MoneyConvertedData` | **Sends, always empty, not confirmed** |
| 0x20B | `LOTTERY2_PRIZE_INFO` | varies | yes | yes | `SecondLotteryPrizesData` | **Sends, always empty, not confirmed** |
| 0x20C | `LOTTERY2_SCORE_INFO` | varies | yes |  |  |  |
| 0x20D | `VIR_PROP_DETAIL_DATA` | varies | yes |  |  |  |
| 0x20E | `PLAY_LOAN_DATA` | varies | yes | yes | `LoanData` | **Sends, always empty, not confirmed** |
| 0x20F | `SEND_DART_FILTER` | 16 | yes |  |  |  |
| 0x210 | `SEND_DART_MINE_POS` | 16 | yes |  |  |  |
| 0x211 | `SEND_DART_MINE_DISAPPER` | varies | yes |  |  |  |
| 0x212 | `RED_BOOK_BASE_INFO` | varies | yes | yes | `RedBookData` | **Sends, always empty, not confirmed** |
| 0x213 | `RED_BOOK_CHEST_INFO` | varies | yes | yes | `RedBookChestsData` | **Sends, always empty, not confirmed** |
| 0x214 | `RED_BOOK_RAND_CHEST` | 12 | yes |  |  |  |
| 0x215 | `RECALL_INFO_NOTICE` | 28 | yes | yes | `ReturnInvitationData` | **Sends, always empty, not confirmed** |
| 0x216 | `RECALL_TOKEN_NOTICE` | 16 | yes |  |  |  |
| 0x217 | `CAMP_INFO` | 78 | yes | yes | `CampData` | **Sends, always empty, not confirmed** |
| 0x218 | `NORTH_WORLD_NOTIFY` | 1 | yes |  |  |  |
| 0x219 | `CAMP_LEVELUP` | 2 | yes |  |  |  |
| 0x21A | `QUERY_TASK_RANK_INFO_RE` | varies | yes | yes | `QuestRankingsData` | **Sends, always empty, not confirmed** |
| 0x21B | `PET_SKILL_DATA` | 68 | yes | yes | `PetSkillsData` | **Sends, always empty, not confirmed** |
| 0x21C | `PET_MASTER_PROP` | 40 | yes |  |  |  |
| 0x21D | `PET_CUR_SKIN` | 8 | yes |  |  |  |
| 0x21E | `PET_SKINS` | varies | yes | yes | `PetLooksData` | **Sends, always empty, not confirmed** |
| 0x21F | `WARDROBE_COLLECT_RE` | 12 | yes |  |  |  |
| 0x220 | `WARDROBE_COVER_RE` | 12 | yes |  |  |  |
| 0x221 | `WARDROBE_DYE_RE` | varies | yes |  |  |  |
| 0x222 | `WARDROBE_EQUIP_RE` | 48 | yes |  |  |  |
| 0x223 | `ILLUSTRATION_REWARD_RE` | 12 | yes |  |  |  |
| 0x224 | `AIRPORT_COLLECT_RE` | 13 | yes |  |  |  |
| 0x225 | `AIRPORT_STRENGTHEN_RE` | 9 | yes |  |  |  |
| 0x226 | `AIRPORT_FAST_INFO` |  | no |  |  |  |
| 0x227 | `EQUIP_ITEM_WITHOUT_INV` | varies | yes |  |  |  |
| 0x228 | `ZOO_COLLECT_RE` | varies | yes |  |  |  |
| 0x229 | `ZOO_DEL_RE` | 8 | yes |  |  |  |
| 0x22A | `ZOO_RENAME_RE` | varies | yes |  |  |  |
| 0x22B | `ILLUSTRATION_TOTAL_REWARD_RE` | 8 | yes |  |  |  |
| 0x22C | `WARDROBE_COLLECT_EGG_RE` | varies | yes |  |  |  |
| 0x22D | `LDBATTLE_NOTICE` | 8 | yes |  |  |  |
| 0x22E | `NOTIFY_EXTERN_VALUE` | varies | yes | yes | `CharacterValuesData` | **Sends, always empty, not confirmed** |
| 0x22F | `CROSS_MATCH_INFO` | varies | yes |  |  |  |
| 0x230 | `CROSS_MATCH_PRE` | 8 | yes |  |  |  |
| 0x231 | `ESCAPE_PLAYER_ENTER_POS` | varies | yes |  |  |  |
| 0x232 | `ESCAPE_BATTLE_INFO` | 16 | yes |  |  |  |
| 0x233 | `ESCAPE_POISON_RING` | 36 | yes |  |  |  |
| 0x234 | `ESCAPE_PARTNER_POS` | 16 | yes |  |  |  |
| 0x235 | `ESCAPE_PLAYER_DISABLE` | 16 | yes |  |  |  |
| 0x236 | `ESCAPE_TEAM_RANK` | varies | yes |  |  |  |
| 0x237 | `ESCAPE_EQU` | 24 | yes |  |  |  |
| 0x238 | `KID_COURSE_BUY` | 2 | yes |  |  |  |
| 0x239 | `KID_COURSE_SELL` | 1 | yes |  |  |  |
| 0x23A | `KID_ADOPT` | varies | yes |  |  |  |
| 0x23B | `KID_COURSE_REFRESH` | 21 | yes |  |  |  |
| 0x23C | `KID_SCHOOL_LEVELUP` | 5 | yes |  |  |  |
| 0x23D | `KID_EQUIP` | 2 | yes |  |  |  |
| 0x23E | `KID_COMPOSITE` | 3 | yes |  |  |  |
| 0x23F | `KID_SCHEDULE` | 4 | yes |  |  |  |
| 0x240 | `KID_INFO` | 128 | yes | yes | `ChildrenData` | **Sends, always empty, not confirmed** |
| 0x241 | `KID_PERCEPTION_INFO` | 8 | yes |  |  |  |
| 0x242 | `KID_WAKE_UP` | 8 | yes |  |  |  |
| 0x243 | `MATURE_CHILD_SYS_INFO` | 8 | yes | yes | `GrownChildrenSystemData` | **Sends, always empty, not confirmed** |
| 0x244 | `MATURE_CHILD_INFO` | varies | yes | yes | `GrownChildrenData` | **Sends, always empty, not confirmed** |
| 0x245 | `KID_CHANGE_MODEL` | 16 | yes |  |  |  |
| 0x246 | `KID_AWRAD_INFO` | varies | yes | yes | `ChildrenRewardsData` | **Sends, always empty, not confirmed** |
| 0x247 | `PLAYER_IMMUNE_STATE` | 8 | yes |  |  |  |
| 0x248 | `HOST_BI_KEY` | 4 | yes |  |  |  |
| 0x249 | `COMMON_DATA_BATCH_SET` | 12 | yes |  |  |  |
| 0x24A | `FAKE_MONSTER_POS` | 25 | yes |  |  |  |
| 0x24B | `SKILL_CHANGE_LEVEL` | varies | yes | yes | `ExtraSkillLevelsData` | **Sends, always empty, not confirmed** |
| 0x24C | `MULTIPLY_STATUS_POINTS` | 4 | yes |  |  |  |
| 0x24D | `MATERIAL_REFINE_RESULT` | 8 | yes |  |  |  |
| 0x24E | `SPEND_CASH` | 8 | yes | yes | `CashSpentData` | **Sends, always empty, not confirmed** |
| 0x24F | `ROLE_PURCHASE_LIMIT_INFO_NOTIFY` | varies | yes | yes | `CharacterPurchaseLimitsData` | **Sends, always empty, not confirmed** |
| 0x250 | `HOST_MOVE_LIMT_RANGE` | 28 | yes |  |  |  |
| 0x251 | `YAOHOU_SPECIAL` | 5 | yes |  |  |  |
| 0x252 | `GUILD_RECORD_HISTORY_RE` | varies | yes |  |  |  |
| 0x253 | `CROSSROOM_LDBBATTLE_PLAYER_FACTION_INFO` | 8 | yes |  |  |  |
| 0x254 | `CAN_SYNC_DIRECTION` | 5 | yes |  |  |  |
| 0x255 | `SYNC_DIRECTION` | 16 | yes |  |  |  |
| 0x256 | `REFLUX_CONSUME` | 12 | yes | yes | `ReturnSpendingData` | **Sends, always empty, not confirmed** |
| 0x257 | `FIGHTRECORD_SNAPSLOT_INIT` | varies | yes | yes | `SavedFightsData` | **Sends, always empty, not confirmed** |
| 0x258 | `FIGHTRECORD_SNAPSLOT_RESULT` | varies | yes |  |  |  |
| 0x259 | `FIGHTRECORD_SNAPSLOT_OPER_RESULT` | 4 | yes |  |  |  |
| 0x25A | `OBJECT_HEAL_RESULT` | 20 | yes |  |  |  |
| 0x25B | `OBJECT_SKILLFILTER_DAMAGE` | 20 | yes | yes | `EffectSourceData` | **Sends** |
| 0x25C | `BLIND_BOX_OPT_RESULT` | 176 | yes |  |  |  |
| 0x25D | `NOTIFY_FASHION_EFFECT` | 20 | yes |  |  |  |
| 0x25E | `AVATAR_INFO` | varies | yes | yes | `PortraitsData` | **Sends, always empty, not confirmed** |
| 0x25F | `ADD_AVATAR` | 4 | yes |  |  |  |
| 0x260 | `BATTLE_OPT_NOTICE` | 12 | yes |  |  |  |
| 0x261 | `ARENA_BATTLE_KILL_INFO` | varies | yes |  |  |  |
| 0x262 | `PEAK_BATTLE_FIGHTER` | varies | yes |  |  |  |
| 0x263 | `WARTOKEN_STATUS_RE` | varies | yes | yes | `WarTokenData` | **Sends, always empty, not confirmed** |
| 0x264 | `WARTOKEN_REWARD_RE` |  | no |  |  |  |
| 0x265 | `GACHA_RESULT` | varies | yes |  |  |  |
| 0x266 | `GACHA_BACKPACK` | varies | yes | yes | `SurpriseStorageData` | **Sends, always empty, not confirmed** |
| 0x267 | `SKILL_CHANGE_WEAPON_FORM` | 8 | yes |  |  |  |
| 0x268 | `RHYTHM_ENERGY_NOTIFY` | 16 | yes |  |  |  |
| 0x269 | `CHANGE_PROF_RECORD_INFO` | varies | yes | yes | `ClassChangesData` | **Sends, always empty, not confirmed** |
| 0x26A | `OWN_EXPLORE_IVTR_DATA` | varies | yes | yes | `RelicBagData` | **Sends, always empty, not confirmed** |
| 0x26B | `OWN_EXPLORE_IVTR_EQUIP_DATA` | varies | yes | yes | `OwnRelicsData` | **Sends, always empty, not confirmed** |
| 0x26C | `EXPLORE_EQUIP_BAG_EQUIP` | 8 | yes |  |  |  |
| 0x26D | `UPDATE_EXPLORE_IVTR_EQUIP_DATA` | varies | yes |  |  |  |
| 0x26E | `DELETE_EXPLORE_IVTR_EQUIP_DATA` | 4 | yes |  |  |  |
| 0x26F | `PRELICSHOP_BUY_RE` | 8 | yes |  |  |  |
| 0x270 | `ACTIVE_SKILL` | 5 | yes |  |  |  |
| 0x271 | `QUERY_PLAYER_RELIC_INFO` | varies | yes | yes | `InspectedRelicsData` | **Sends, always empty, not confirmed** |
| 0x272 | `QUERY_PLAYER_RUNE_INFO` | varies | yes | yes | `InspectedRunesData` | **Sends, always empty, not confirmed** |
| 0x273 | `TIGER_MARKET_SELL_RESULT` | 12 | yes |  |  |  |
| 0x274 | `TIGER_MARKET_EXTRA_REWARD` | varies | yes |  |  |  |
| 0x275 | `TOURNAMENT_NOTIFY_START_ROLE_ID` | 8 | yes |  |  |  |
| 0x276 | `TOURNAMENT_NOTIFY_RATIO` | 6 | yes |  |  |  |
| 0x277 | `TOURNAMENT_NOTIFY_STATE` | 8 | yes |  |  |  |
| 0x278 | `TOURNAMENT_NOTIFY_END` | 1 | yes |  |  |  |
| 0x279 | `GREENSERVER_TRADE_TIME` | 8 | yes | yes | `GreenServerTradeData` | **Sends, always empty, not confirmed** |
| 0x27A | `GREENSERVER_COST_LIMIT` | 8 | yes | yes | `GreenServerLimitData` | **Sends, always empty, not confirmed** |
| 0x27B | `SEND_ALL_DATA_END` | varies | yes | yes | `AllDataSent` | **Sends, not confirmed** |
| 0x27C | `PLAYER_CHANGE_VISUAL_STATE` | 8 | yes |  |  |  |
| 0x27D | `LEADER_CHANGE_PICKUP_VOTE` | 12 | yes |  |  |  |
| 0x27E | `TEAM_PICKUP_RESULT` | 8 | yes |  |  |  |
| 0x27F | `TEAM_SORT_LIST` | varies | yes |  |  |  |
| 0x280 | `BATTLE_SURVIVE_SCORE` | 16 | yes | yes | `SurvivalScoreData` | **Sends, always empty, not confirmed** |
| 0x281 | `COPY_EQUIP_CODE` | varies | yes |  |  |  |
| 0x282 | `GET_ALL_DATA_FINISH_RE` | varies | yes | yes | `AllDataConfirmed` | **Sends** |
| 0x283 | `BATCH_USE_ITEM_BEGIN` | varies | yes |  |  |  |
| 0x284 | `BATCH_USE_ITEM_END` | varies | yes |  |  |  |
| 0x285 | `TOWER_CHALLENGE_2025_RESULT_NOTIFY` | 8 | yes |  |  |  |
| 0x286 | `TOWER_CHALLENGE_2025_CMD_RESPONSE` | 4 | yes |  |  |  |
| 0x287 | `VIRTUAL_RUNE_SKILL` | varies | yes |  |  |  |
| 0x288 | `VIRTUAL_PASSIVE_SKILL` | varies | yes |  |  |  |
| 0x289 | `RED_BOOK_BATCH_AWARD` | 4 | yes |  |  |  |

## Game messages from the client

They travel inside packet 0x22. The client scrambles their numbers:

```
number sent = id ^ 0x25A ^ session key
```

AngelEmu's session key is 1, so its code and its log show `id ^ 0x25B`, in the
**In the log** column.

The list comes from the 538 places where the client sends a message. One of them takes
the number from elsewhere, so a few ids may be missing. **Size** is in bytes,
without the message number.

| Id | Name in the client | In the log | Size | Recorded | Name in AngelEmu | AngelEmu |
|---|---|---|---|---|---|---|
| 0x00 | `PLAYER_MOVE` | 0x25B | varies | yes | `Move` | **Receives** |
| 0x01 | `LOGOUT` | 0x25A | 4 | yes | `Logout` | **Receives** |
| 0x02 | `SELECT_TARGET` | 0x259 | 4 | yes | `SelectTarget` | **Receives** |
| 0x03 | `NORMAL_ATTACK` | 0x258 | 1 | yes | `Attack` | **Receives** |
| 0x04 | `REVIVE_VILLAGE` | 0x25F | 4 |  | `ReviveInTown` | **Receives** |
| 0x05 | `REVIVE_ITEM` | 0x25E | 4 |  |  |  |
| 0x06 | `PICKUP` | 0x25D | 8 | yes | `PickUp` | **Receives, not confirmed** |
| 0x07 | `STOP_MOVE` | 0x25C | 20 | yes | `StopMoving` | **Receives** |
| 0x08 | `UNSELECT` | 0x253 | 0 | yes | `ClearTarget` | **Receives** |
| 0x09 | `GET_ITEM_INFO` | 0x252 | 2 | yes | `ItemDetails` | **Receives, not confirmed** |
| 0x0B | `GET_IVTR_DETAIL` | 0x250 | 1 |  | `BagDetails` | **Receives** |
| 0x0C | `EXG_IVTR_ITEM` | 0x257 | 2 |  | `ExchangeItems` | **Receives** |
| 0x0D | `MOVE_IVTR_ITEM` | 0x256 | 6 |  | `MoveItem` | **Receives** |
| 0x0E | `DROP_IVTR_ITEM` | 0x255 | 5 |  | `DropItem` | **Receives** |
| 0x0F | `DROP_EQUIP_ITEM` | 0x254 | 1 |  | `DropEquipment` | **Receives, not confirmed** |
| 0x10 | `EXG_EQUIP_ITEM` | 0x24B | 2 |  | `ExchangeEquipment` | **Receives, not confirmed** |
| 0x11 | `EQUIP_ITEM` | 0x24A | 2 | yes | `Equip` | **Receives** |
| 0x12 | `MOVE_ITEM_TO_EQUIP` | 0x249 | 2 |  |  |  |
| 0x13 | `GOTO` | 0x248 | 12 |  |  |  |
| 0x14 | `THROW_MONEY` | 0x24F | 4 |  |  |  |
| 0x15 | `GET_EXT_PROP` | 0x24E | 0 | yes | `OwnProperties` | **Receives, not confirmed** |
| 0x16 | `SET_STATUS_POINT` | 0x24D | 16 | yes | `AddAttributes` | **Receives, not confirmed** |
| 0x1B | `TEAM_INVITE` | 0x240 | 4 |  |  |  |
| 0x1C | `TEAM_AGREE_INVITE` | 0x247 | 8 |  |  |  |
| 0x1D | `TEAM_REJECT_INVITE` | 0x246 | 4 |  |  |  |
| 0x1E | `TEAM_LEAVE_PARTY` | 0x245 | 0 |  |  |  |
| 0x1F | `TEAM_KICK_MEMBER` | 0x244 | 4 |  |  |  |
| 0x20 | `TEAM_MEMBER_POS` | 0x27B | varies |  |  |  |
| 0x21 | `GET_OTHER_EQUIP` | 0x27A | varies | yes | `Equipment` | **Receives** |
| 0x22 | `TEAM_SET_PICKUP` | 0x279 | 2 |  |  |  |
| 0x23 | `SEVNPC_HELLO` | 0x278 | 4 | yes | `Greet` | **Receives** |
| 0x24 | `SEVNPC_GET_CONTENT` | 0x27F | 4 |  |  |  |
| 0x25 | `SEVNPC_SERVE` | 0x27E | varies | yes | `NpcService` | **Receives** |
| 0x27 | `GET_ALL_DATA` | 0x27C | 3 | yes | `AllData` | **Receives** |
| 0x28 | `USE_ITEM` | 0x273 | 11 | yes | `UseItem` | **Receives** |
| 0x29 | `CAST_SKILL` | 0x272 | varies | yes | `CastSkill` | **Receives** |
| 0x2A | `CANCEL_ACTION` | 0x271 | 0 | yes | `CancelAction` | **Receives** |
| 0x2B | `CHARGE_E_FLYSWORD` | 0x270 | 5 |  |  |  |
| 0x2C | `CHARGE_FLYSWORD` | 0x277 | 10 |  |  |  |
| 0x2D | `USE_ITEM_T` | 0x276 | 8 |  |  |  |
| 0x2E | `SIT_DOWN` | 0x275 | 0 | yes | `SitDown` | **Receives** |
| 0x2F | `STAND_UP` | 0x274 | 0 | yes | `StandUp` | **Receives** |
| 0x30 | `EMOTE_ACTION` | 0x26B | 2 |  | `Emote` | **Receives, not confirmed** |
| 0x31 | `TASK_NOTIFY` | 0x26A | varies | yes | `Quest` | **Receives** |
| 0x32 | `ASSIST_SELECT` | 0x269 | 4 |  |  |  |
| 0x33 | `CONTINUE_ACTION` | 0x268 | 0 |  |  |  |
| 0x35 | `GET_ITEM_INFO_LIST` | 0x26E | varies | yes | `ItemsDetails` | **Receives, not confirmed** |
| 0x36 | `GATHER_MATERIAL` | 0x26D | 16 |  |  |  |
| 0x37 | `GET_TRASHBOX_INFO` | 0x26C | 2 |  |  |  |
| 0x38 | `EXG_TRASHBOX_ITEM` | 0x263 | 3 |  |  |  |
| 0x39 | `MOVE_TRASHBOX_ITEM` | 0x262 | 7 |  |  |  |
| 0x3A | `EXG_TRASHBOX_IVTR` | 0x261 | 3 |  |  |  |
| 0x3B | `TRASHBOX_ITEM_TO_IVTR` | 0x260 | 7 |  |  |  |
| 0x3C | `IVTR_ITEM_TO_TRASHBOX` | 0x267 | 7 |  |  |  |
| 0x3D | `EXG_TRASHBOX_MONEY` | 0x266 | 9 |  |  |  |
| 0x3E | `TRICK_ACTION` | 0x265 | 1 |  |  |  |
| 0x3F | `SET_ADV_DATA` | 0x264 | 8 |  |  |  |
| 0x41 | `TEAM_ASK_TO_JOIN` | 0x21A | 4 |  |  |  |
| 0x42 | `TEAM_REPLY_JOIN_ASK` | 0x219 | 5 |  |  |  |
| 0x43 | `QUERY_PLAYER_INFO_1` | 0x218 | varies |  |  |  |
| 0x44 | `QUERY_NPC_INFO_1` | 0x21F | varies |  |  |  |
| 0x45 | `SESSION_EMOTE` | 0x21E | 2 |  |  |  |
| 0x46 | `CON_EMOTE_REQUEST` | 0x21D | 6 |  |  |  |
| 0x48 | `CHANGE_TEAM_LEADER` | 0x213 | 4 |  |  |  |
| 0x4B | `ENTER_SANCTUARY` | 0x210 | 4 | yes | `EnterSafeZone` | **Receives, not used yet** |
| 0x4C | `OPEN_BOOTH` | 0x217 | varies |  |  |  |
| 0x4D | `CLOSE_BOOTH` | 0x216 | 0 |  |  |  |
| 0x4E | `QUERY_BOOTH_NAME` | 0x215 | varies | yes | `StallNames` | **Receives, not used yet** |
| 0x50 | `CAST_INSTANT_SKILL` | 0x20B | varies | yes | `CastInstantSkill` | **Receives** |
| 0x52 | `ENABLE_PVP_STATE` | 0x209 | 0 |  |  |  |
| 0x53 | `DISABLE_PVP_STATE` | 0x208 | 0 |  |  |  |
| 0x54 | `OPEN_BOOTH_TEST` | 0x20F | 0 |  |  |  |
| 0x55 | `SWITCH_FASHION_MODE` | 0x20E | 0 |  |  |  |
| 0x56 | `ENTER_INSTANCE` | 0x20D | 8 |  |  |  |
| 0x57 | `REVIVAL_AGREE` | 0x20C | 4 |  |  |  |
| 0x58 | `NOTIFY_POS_IN_TEAM` | 0x203 | 0 |  |  |  |
| 0x59 | `CAST_POS_SKILL` | 0x202 | varies |  |  |  |
| 0x5A | `ACTIVE_RUSH_FLY` | 0x201 | 4 |  |  |  |
| 0x5B | `QUERY_DOUBLE_EXP` | 0x200 | 0 |  |  |  |
| 0x5C | `DUEL_REQUEST` | 0x207 | 4 |  |  |  |
| 0x5D | `DUEL_REPLY` | 0x206 | 8 |  |  |  |
| 0x5E | `BIND_PLAYER_REQUEST` | 0x205 | 8 |  |  |  |
| 0x5F | `BIND_PLAYER_INVITE` | 0x204 | 8 |  |  |  |
| 0x60 | `BIND_PLAYER_REQUEST_REPLY` | 0x23B | 12 |  |  |  |
| 0x61 | `BIND_PLAYER_INVITE_REPLY` | 0x23A | 12 |  |  |  |
| 0x62 | `CANCEL_BIND_PLAYER` | 0x239 | 0 |  |  |  |
| 0x63 | `GET_OTHER_EQUIP_DETAIL` | 0x238 | 4 | yes | `Inspect` | **Receives, not confirmed** |
| 0x64 | `SUMMON_PET` | 0x23F | 4 | yes | `SummonPet` | **Receives** |
| 0x65 | `RECALL_PET` | 0x23E | 0 |  | `RecallPet` | **Receives** |
| 0x66 | `BANISH_PET` | 0x23D | 4 |  | `BanishPet` | **Receives, not confirmed** |
| 0x67 | `PET_CTRL` | 0x23C | varies |  |  |  |
| 0x68 | `DEBUG_DELIVER_CMD` | 0x233 | varies |  |  |  |
| 0x69 | `DEBUG_GS_CMD` | 0x232 | varies |  |  |  |
| 0x6A | `MALL_SHOPPING` | 0x231 | varies |  |  |  |
| 0x6D | `USE_ITEM_WITH_ARG` | 0x236 | varies |  |  |  |
| 0x6E | `QUERY_CASH_INFO` | 0x235 | 0 | yes | `Cash` | **Receives, not confirmed** |
| 0x6F | `ELF_ADD_ATTRIBUTE` | 0x234 | 8 |  |  |  |
| 0x70 | `ELF_ADD_GENIUS` | 0x22B | 10 |  |  |  |
| 0x71 | `ELF_PLAYER_INSERT_EXP` | 0x22A | 5 |  |  |  |
| 0x72 | `ELF_EQUIP_ITEM` | 0x229 | 1 |  |  |  |
| 0x73 | `ELF_CHANGE_SECURE_STATUS` | 0x228 | 1 |  |  |  |
| 0x74 | `CAST_ELF_SKILL` | 0x22F | varies | yes | `CastGenieSkill` | **Receives, not used yet** |
| 0x75 | `RECHARGE_EQUIPPED_ELF` | 0x22E | 5 |  |  |  |
| 0x76 | `GET_MALL_ITEM_PRICE` | 0x22D | 4 | yes | `CashShopPrices` | **Receives, not confirmed** |
| 0x77 | `EQUIP_FASHION_ITEM` | 0x22C | 6 |  |  |  |
| 0x78 | `CHECK_SECURITY_PASSWD` | 0x223 | varies | yes | `CheckStoragePassword` | **Receives, not confirmed** |
| 0x79 | `NOTIFY_FORCE_ATTACK` | 0x222 | 2 | yes | `ForceAttack` | **Receives, no answer** |
| 0x7A | `DIVIDEND_MALL_SHOPPING` | 0x221 | varies |  |  |  |
| 0x7B | `GET_DIVIDEND_MALL_ITEM_PRICE` | 0x220 | 4 |  |  |  |
| 0x7C | `CHOOSE_MULTI_EXP` | 0x227 | 4 |  |  |  |
| 0x7D | `TOGGLE_MULTI_EXP` | 0x226 | 1 |  |  |  |
| 0x7E | `MULTI_EXCHANGE_ITEM` | 0x225 | varies |  |  |  |
| 0x7F | `SYSAUCTION_OP` | 0x224 | varies | yes | `SystemAuction` | **Receives, not confirmed** |
| 0x80 | `CALC_NETWORK_DELAY` | 0x2DB | 4 | yes | `Ping` | **Receives** |
| 0x81 | `GET_FACTION_FORTRESS_INFO` | 0x2DA | 0 |  |  |  |
| 0x82 | `CONGREGATE_REPLY` | 0x2D9 | 6 |  |  |  |
| 0x83 | `GET_FORCE_GLOBAL_DATA` | 0x2D8 | 0 |  |  |  |
| 0x84 | `PRODUCE4_CHOOSE` | 0x2DF | 1 |  |  |  |
| 0x85 | `RECHARGE_ONLINE_AWARD` | 0x2DE | varies |  |  |  |
| 0x86 | `TOGGLE_ONLINE_AWARD` | 0x2DD | 5 |  |  |  |
| 0x87 | `QUERY_PROFIT_TIME` | 0x2DC | 0 |  |  |  |
| 0x88 | `ENTER_PK_PROTECTED` | 0x2D3 | 0 | yes | `EnterPvpProtection` | **Receives, no answer** |
| 0x89 | `COUNTRYBATTLE_GET_PERSONAL_SCORE` | 0x2D2 | 0 |  |  |  |
| 0x8A | `GET_SERVER_TIMESTAMP` | 0x2D1 | 0 | yes | `ServerTime` | **Receives** |
| 0x8B | `COUNTRYBATTLE_LEAVE` | 0x2D0 | 0 |  |  |  |
| 0x8C | `GET_CASH_MONEY_EXCHG_RATE` | 0x2D7 | 0 | yes | `CashExchangeRate` | **Receives, not confirmed** |
| 0x8D | `EVOLUTION_PET` | 0x2D6 | 8 |  |  |  |
| 0x8E | `ADD_PET_EXP` | 0x2D5 | 8 |  |  |  |
| 0x8F | `REBUILD_PET_NATURE` | 0x2D4 | 8 |  |  |  |
| 0x90 | `REBUILD_PET_INHERIT_RATIO` | 0x2CB | 8 |  |  |  |
| 0x91 | `PET_REBUILD_INHERIT_CHOOSE` | 0x2CA | 1 |  |  |  |
| 0x92 | `PET_REBUILD_NATURE_CHOOSE` | 0x2C9 | 1 |  |  |  |
| 0x93 | `EXCHANGE_WANMEI_YINPIAO` | 0x2C8 | 5 |  |  |  |
| 0x95 | `PLAYER_ASK_FOR_PRESENT` | 0x2CE | 16 |  |  |  |
| 0x96 | `MERIDIANS_IMPACT` | 0x2CD | 4 |  |  |  |
| 0x97 | `COUNTRYBATTLE_GET_STRONGHOLD_STATE` | 0x2CC | 0 |  |  |  |
| 0x98 | `QUERY_TOUCH_POINT` | 0x2C3 | 0 |  |  |  |
| 0x99 | `SPEND_TOUCH_POINT` | 0x2C2 | 24 |  |  |  |
| 0x9A | `QUERY_TITLE` | 0x2C1 | 4 | yes | `Titles` | **Receives, not confirmed** |
| 0x9B | `CHANGE_CURR_TITLE` | 0x2C0 | 2 |  |  |  |
| 0x9C | `DAILY_SIGNIN` | 0x2C7 | 0 |  |  |  |
| 0x9D | `LATE_SIGNIN` | 0x2C6 | 5 |  |  |  |
| 0x9E | `APPLY_SIGNINAWARD` | 0x2C5 | 0 |  |  |  |
| 0x9F | `REFRESH_SIGNIN` | 0x2C4 | 0 |  |  |  |
| 0xA0 | `SWITCH_IN_PARALLEL_WORLD` | 0x2FB | 4 |  |  |  |
| 0xA1 | `QUERY_PARALLEL_WORLD` | 0x2FA | 0 | yes | `ParallelWorlds` | **Receives, not confirmed** |
| 0xA2 | `GET_REINCARNATION_TOME` | 0x2F9 | 0 | yes | `ReincarnationBook` | **Receives, not confirmed** |
| 0xA3 | `REWRITE_REINCARNATION_TOME` | 0x2F8 | 8 |  |  |  |
| 0xA4 | `ACTIVATE_REINCARNATION_TOME` | 0x2FF | 1 |  |  |  |
| 0xA5 | `QUERY_UNIQUE_DATA` | 0x2FE | varies | yes | `WorldValues` | **Receives, not confirmed** |
| 0xA6 | `AUTO_TEAM_SET_GOAL` | 0x2FD | 6 | yes | `AutoTeamGoal` | **Receives, not confirmed** |
| 0xA7 | `AUTO_TEAM_JUMP_TO_GOAL` | 0x2FC | 4 |  |  |  |
| 0xA8 | `TRICKBATTLE_LEAVE` | 0x2F3 | 0 |  |  |  |
| 0xA9 | `TRICKBATTLE_UPGRADE_CHARIOT` | 0x2F2 | 4 |  |  |  |
| 0xAA | `SWALLOW_GENERALCARD` | 0x2F1 | 7 |  |  |  |
| 0xAB | `EQUIP_TRASHBOX_ITEM` | 0x2F0 | 3 |  |  |  |
| 0xAC | `QUERY_TRICKBATTLE_CHARIOTS` | 0x2F7 | 0 |  |  |  |
| 0xAD | `QUERY_BATTLE_LIVE_SHOW` | 0x2F6 | 0 |  |  |  |
| 0xAE | `SEND_MASS_MAIL` | 0x2F5 | varies |  |  |  |
| 0xAF | `RANDOM_MALL_SHOPPING` | 0x2F4 | 12 | yes | `RandomShop` | **Receives, no answer** |
| 0xB0 | `QUERY_MAFIA_PVP_INFO` | 0x2EB | 4 |  |  |  |
| 0xB1 | `QUERY_CAN_INHERIT_ADDONS` | 0x2EA | 5 |  |  |  |
| 0xB2 | `ACTIVATE_REGION_WAYPOINTS` | 0x2E9 | varies | yes | `RegionPlaces` | **Receives, no answer** |
| 0xB3 | `INSTANCE_REENTER_REQUEST` | 0x2E8 | 1 |  |  |  |
| 0xB4 | `ASTROLABE_OPERATE_REQUEST` | 0x2EF | varies |  |  |  |
| 0xB5 | `SOLO_CHALLENGE_OPERATE_REQUEST` | 0x2EE | varies |  |  |  |
| 0xB6 | `SELF_FIGHT_SCORE_REQUEST` | 0x2ED | 4 |  |  |  |
| 0xB7 | `MNFACTION_GET_DOMAIN_DATA` | 0x2EC | 0 |  |  |  |
| 0xB8 | `PICK_UP_ALL` | 0x2E3 | varies |  |  |  |
| 0xB9 | `FIX_POSITION_TRANSMIT_OPERATE_REQUEST` | 0x2E2 | varies |  |  |  |
| 0xBA | `REMOTE_REPAIR` | 0x2E1 | 0 |  |  |  |
| 0xBB | `GET_VIP_CASH_MALL_ITEM_PRICE` | 0x2E0 | 4 | yes | `VipShopPrices` | **Receives, not confirmed** |
| 0xBC | `VIP_CASH_MALL_SHOPPING` | 0x2E7 | varies |  |  |  |
| 0xBD | `UPDATE_ENEMYLIST` | 0x2E6 | 5 |  |  |  |
| 0xBE | `LOCKUP_ENEMY` | 0x2E5 | 4 |  |  |  |
| 0xBF | `RESURRECT_BY_CASH` | 0x2E4 | 4 |  |  |  |
| 0xC0 | `HOME_OPERATE_REQUEST` | 0x29B | varies |  |  |  |
| 0xC1 | `HOME_LEAVE` | 0x29A | 1 |  |  |  |
| 0xC2 | `HOME_REFRESH_TASK` | 0x299 | 1 |  |  |  |
| 0xC3 | `HOME_KICKOUT_PLAYERS` | 0x298 | varies |  |  |  |
| 0xC4 | `HOME_ENTER_REQUEST` | 0x29F | 12 |  |  |  |
| 0xC5 | `LOTTERY_TICKET_OPERATE_REQUEST` | 0x29E | varies |  |  |  |
| 0xC6 | `HOME_MIRROR_OPERATE_REQUEST` | 0x29D | varies |  |  |  |
| 0xC7 | `PLAYER_ADDITION_TRASHBOX_OPERATE_REQUEST` | 0x29C | 12 |  |  |  |
| 0xC8 | `PGP_ONLINE_INFO` | 0x293 | 1 |  |  |  |
| 0xC9 | `ARENA_OPERATE_REQUEST` | 0x292 | varies |  |  |  |
| 0xCA | `PLAYER_RUNES_OPERATE` | 0x291 | varies | yes | `Runes` | **Receives, not confirmed** |
| 0xCB | `ARENA_CHANGE_DS_REQUEST` | 0x290 | 4 |  |  |  |
| 0xCC | `ARENA_BATTLE_LEAVE` | 0x297 | 0 |  |  |  |
| 0xCD | `CARRIER_OPERATE_UP` | 0x296 | 12 |  |  |  |
| 0xCE | `CARRIER_OPERATE_DOWN` | 0x295 | 8 |  |  |  |
| 0xCF | `PLAYER_VOTE` | 0x294 | 8 |  |  |  |
| 0xD0 | `ARENA_INVITE_REFUSE` | 0x28B | 8 |  |  |  |
| 0xD1 | `FACTION_FIELD_BATTLE_OPERATE_REQUEST` | 0x28A | varies |  |  |  |
| 0xD2 | `FACTION_OPERATE_REQUEST` | 0x289 | varies |  |  |  |
| 0xD3 | `DEBUG_FACTION_CMD` | 0x288 | varies |  |  |  |
| 0xD4 | `DRIFTBOTTLE_OPERATE_REQUEST` | 0x28F | varies |  |  |  |
| 0xD5 | `GET_FACTION_PET_INFO` | 0x28E | 0 |  |  |  |
| 0xD6 | `GET_FACTION_FORTRESS_FARM_INFO` | 0x28D | 0 |  |  |  |
| 0xD7 | `ENTER_CHARACTER_LIMIT_REGION` | 0x28C | 0 |  |  |  |
| 0xD8 | `LEAVE_SPECAIL_REGION` | 0x283 | 0 |  |  |  |
| 0xD9 | `FACTION_CROSS_BATTLE_OPERATE_REQUEST` | 0x282 | varies |  |  |  |
| 0xDA | `GENERALCARD_OPERATOR` | 0x281 | 24 |  |  |  |
| 0xDB | `FACTION_FORTRESS_LEAVE` | 0x280 | 0 |  |  |  |
| 0xDC | `OFFLINE_WAR_ENTER_LEAVE` | 0x287 | 8 |  |  |  |
| 0xDD | `ENGRAVE_CHOOSE` | 0x286 | 1 |  |  |  |
| 0xDE | `MASTER_OPERATE_REQUEST` | 0x285 | varies |  |  |  |
| 0xDF | `TASK_STORY_OPT` | 0x284 | varies |  |  |  |
| 0xE0 | `EQUIP_SET_ADDON_CHOOSE` | 0x2BB | 8 |  |  |  |
| 0xE1 | `ITEM_HORCRUX_OPERATE` | 0x2BA | varies |  |  |  |
| 0xE2 | `ITEM_SPRITE_OPERATE` | 0x2B9 | varies |  |  |  |
| 0xE3 | `CAST_INDEPENDENT_SKILL` | 0x2B8 | varies |  |  |  |
| 0xE4 | `SPOUSE_OPERATE_REQUEST` | 0x2BF | 4 |  |  |  |
| 0xE5 | `GET_FIRST_RECHARGE_GIFT` | 0x2BE | 4 |  |  |  |
| 0xE6 | `QUIZ_OPERATE` | 0x2BD | 8 | yes | `Quiz` | **Receives, no answer** |
| 0xE7 | `USE_ITEM_WITH_TARGET2` | 0x2BC | 12 |  |  |  |
| 0xE8 | `USE_ITEM_WITH_SELF` | 0x2B3 | 8 |  |  |  |
| 0xE9 | `SAFE_LOCK_PASSWD` | 0x2B2 | varies |  |  |  |
| 0xEA | `MONEY_CONVERT` | 0x2B1 | 5 |  |  |  |
| 0xEB | `COSMEITC_END` | 0x2B0 | 4 |  |  |  |
| 0xEC | `LOTTERY_TICKET2_OPT_REQUEST` | 0x2B7 | 5 |  |  |  |
| 0xED | `QUERY_PLAYER_VIR_PROP_INFO` | 0x2B6 | 8 |  |  |  |
| 0xEE | `RED_BOOK_OPERATE_REQUEST` | 0x2B5 | 12 |  |  |  |
| 0xEF | `RECALL_BIND_REQUEST` | 0x2B4 | 17 |  |  |  |
| 0xF0 | `CAMP_OPERATE_REQUEST` | 0x2AB | 8 | yes | `Camp` | **Receives, not confirmed** |
| 0xF1 | `CAMP_TOKEN_OPERATE` | 0x2AA | varies |  |  |  |
| 0xF2 | `QUERY_TASK_RANK_INFO` | 0x2A9 | varies | yes | `QuestRankings` | **Receives, not confirmed** |
| 0xF3 | `EDIT_PET_SKILL` | 0x2A8 | 8 |  |  |  |
| 0xF4 | `GET_PET_PROP` | 0x2AF | 0 |  |  |  |
| 0xF5 | `PET_SKIN_OPERATE` | 0x2AE | 12 |  |  |  |
| 0xF6 | `WARDROBE_COLLECT` | 0x2AD | 4 |  |  |  |
| 0xF7 | `ILLUSTRATION_REWARD` | 0x2AC | 8 |  |  |  |
| 0xF8 | `WARDROBE_COVER` | 0x2A3 | 12 |  |  |  |
| 0xF9 | `WARDROBE_EQUIP` | 0x2A2 | varies |  |  |  |
| 0xFA | `WARDROBE_INFO` | 0x2A1 | 12 | yes | `Wardrobe` | **Receives, no answer** |
| 0xFB | `AIRPORT_COLLECT` | 0x2A0 | 4 |  |  |  |
| 0xFC | `AIRPORT_EQUIP` | 0x2A7 | 4 |  |  |  |
| 0xFF | `ZOO_COLLECT` | 0x2A4 | 4 |  |  |  |
| 0x100 | `ZOO_INSTALL` | 0x35B | 4 |  |  |  |
| 0x101 | `ZOO_DEL` | 0x35A | 4 |  |  |  |
| 0x102 | `ILLUSTRATION_TOTAL_REWARD` | 0x359 | 4 |  |  |  |
| 0x103 | `WARDROBE_COLLECT_EGG` | 0x358 | 24 |  |  |  |
| 0x104 | `CROSS_MATCH_OPERATE` | 0x35F | 12 |  |  |  |
| 0x105 | `CROSS_MATCH_CHANGE_DS_REQUEST` | 0x35E | 4 |  |  |  |
| 0x106 | `ESCAPE_CHOOSE_POS` | 0x35D | 8 |  |  |  |
| 0x107 | `ESCAPE_CHANGE_EUQ` | 0x35C | 12 |  |  |  |
| 0x108 | `ESCAPE_BATTLE_LEAVE` | 0x353 | 0 |  |  |  |
| 0x109 | `KID_OPERATION` | 0x352 | 2 |  |  |  |
| 0x10A | `KID_EQUIP` | 0x351 | 2 |  |  |  |
| 0x10B | `KID_COMPOSITE` | 0x350 | 3 |  |  |  |
| 0x10C | `MATURE_CHILD_OPERATE` | 0x357 | varies |  |  |  |
| 0x10D | `SIGNIN_REWARD` | 0x356 | 8 |  |  |  |
| 0x10E | `NEWHAND_ACTIVITY` | 0x355 | 16 |  |  |  |
| 0x10F | `SWITCH_HIDE_FASHION_WEAPON` | 0x354 | 0 |  |  |  |
| 0x111 | `GET_ACTIVE_TASK_REWARD` | 0x34A | varies |  |  |  |
| 0x112 | `OB_EXIT_GUILD_WAR` | 0x349 | 0 |  |  |  |
| 0x113 | `EXIT_CROSS_ROOM` | 0x348 | 0 |  |  |  |
| 0x114 | `SYNC_DIRECTION` | 0x34F | 12 |  |  |  |
| 0x115 | `REFLUX_OP` | 0x34E | 16 |  |  |  |
| 0x116 | `FIGHTRECORD_SNAPSLOT_QUERY` | 0x34D | 4 |  |  |  |
| 0x117 | `FIGHTRECORD_SNAPSLOT_SAVE` | 0x34C | 4 |  |  |  |
| 0x118 | `FIGHTRECORD_SNAPSLOT_DEL` | 0x343 | 4 |  |  |  |
| 0x119 | `BLIND_BOX` | 0x342 | 8 |  |  |  |
| 0x11A | `EQUIP_AVATAR` | 0x341 | 4 |  |  |  |
| 0x11B | `FASHION_ILLUSION` | 0x340 | 4 |  |  |  |
| 0x11C | `CANCEL_BAOYUAN` | 0x347 | 4 |  |  |  |
| 0x11D | `BATTLE_OPT_REQUEST` | 0x346 | 12 |  |  |  |
| 0x11E | `PEAK_CHANGE_DS_REQUEST` | 0x345 | 4 |  |  |  |
| 0x120 | `WARTOKEN_REWARD` | 0x37B | 5 |  |  |  |
| 0x121 | `WARTOKEN_ITEM_BUY` | 0x37A | 5 |  |  |  |
| 0x122 | `GET_WEEK_ACTIVE_PHASE_REWARD` | 0x379 | 0 |  |  |  |
| 0x123 | `GACHA_REQUEST` | 0x378 | 8 |  |  |  |
| 0x124 | `GACHA_MOVE_ITEM_TO_INVENTORY` | 0x37F | 4 |  |  |  |
| 0x125 | `JUMP_TO_GLOBAL_WAYPOINT` | 0x37E | 4 |  |  |  |
| 0x126 | `WATCH_ARENA_PEAK` | 0x37D | 8 |  |  |  |
| 0x127 | `FASHION_RETURN_GACHA` | 0x37C | 4 |  |  |  |
| 0x128 | `GET_CHANGE_PROF_RECORDS` | 0x373 | 0 | yes | `ClassChanges` | **Receives, not confirmed** |
| 0x129 | `GET_ACHIEVEMENT_REWARD` | 0x372 | 4 |  |  |  |
| 0x12A | `PANGU_WEAR_QIHUN_EQUIPMENT` | 0x371 | 8 |  |  |  |
| 0x12B | `PANGU_FORTIFY_QIHUN_EQUIPMENT` | 0x370 | varies |  |  |  |
| 0x12D | `PANGU_SYSTEM_REQUEST` | 0x376 | 6 |  |  |  |
| 0x12E | `RELIC_REINCARNATION` | 0x375 | 20 |  |  |  |
| 0x12F | `DONGLU_PRODUCE` | 0x374 | 12 |  |  |  |
| 0x130 | `PRELICSHOP_SELL` | 0x36B | 8 |  |  |  |
| 0x131 | `PRELICSHOP_CANCEL_SELL` | 0x36A | 8 |  |  |  |
| 0x132 | `PRELICSHOP_BUY` | 0x369 | 16 |  |  |  |
| 0x133 | `TASK_TAKEAWAY_SPEC_ITEM` | 0x368 | 8 |  |  |  |
| 0x134 | `RELIC_LOCK` | 0x36F | 9 |  |  |  |
| 0x135 | `PRELICSHOP_DRAW_CASH` | 0x36E | 0 |  |  |  |
| 0x137 | `TIGER_MARKET_SELL` | 0x36C | 4 |  |  |  |
| 0x138 | `TIGER_MARKET_GET_ITEM` | 0x363 | 0 |  |  |  |
| 0x13A | `TOURNAMENT_CANCEL_PAIR` | 0x361 | 0 |  |  |  |
| 0x13B | `TOURNAMENT_GET_REWARD` | 0x360 | 2 |  |  |  |
| 0x13C | `TOURNAMENT_RESET_LIFE` | 0x367 | 0 |  |  |  |
| 0x13D | `TEAM_CHANGE_POSITION` | 0x366 | 8 |  |  |  |
| 0x13E | `TEAM_CHANGE_PICKUP` | 0x365 | 4 |  |  |  |
| 0x13F | `TEAM_CHANGE_PICKUP_ANSWER` | 0x364 | 9 |  |  |  |
| 0x140 | `QUESTIONNAIRE2024_SUBMIT` | 0x31B | varies |  |  |  |
| 0x141 | `LEARN_SKILL` | 0x31A | 4 | yes | `LearnSkill` | **Receives** |
| 0x142 | `GET_ALL_DATA_FINISH` | 0x319 | 0 | yes | `AllDataReceived` | **Receives** |
| 0x143 | `LDBATTLE_OB_REQUEST` | 0x318 | 8 |  |  |  |
| 0x144 | `TOWER_CHALLENGE2025_OPT` | 0x31F | 5 |  |  |  |
| 0x2711 | `GM_MOVETO_PLAYER` | 0x254A | 4 |  |  |  |
| 0x2712 | `GM_CALLIN_PLAYER` | 0x2549 | 4 |  |  |  |
| 0x2714 | `GM_INVISIBLE` | 0x254F | 0 |  |  |  |
| 0x2715 | `GM_INVINCIBLE` | 0x254E | 0 |  |  |  |
| 0x2716 | `GM_GENERATE` | 0x254D | 4 |  |  |  |
| 0x2717 | `GM_ACTIVE_SPAWNER` | 0x254C | 5 |  |  |  |
| 0x2718 | `GM_GENERATE_MOB` | 0x2543 | varies |  |  |  |
| 0x2721 | `GM_GET_COMMON_VALUE` | 0x257A | 4 |  |  |  |
| 0x2722 | `GM_QUERY_SPEC_ITEM` | 0x2579 | 8 |  |  |  |
| 0x2723 | `GM_REMOVE_SPEC_ITEM` | 0x2578 | 14 |  |  |  |
| 0x2724 | `GM_OPEN_ACTIVITY` | 0x257F | 5 |  |  |  |
| 0x2725 | `GM_CHANGE_DS` | 0x257E | 4 |  |  |  |
| 0x2726 | `GM_QUERY_UNIQUE_DATA` | 0x257D | 4 |  |  |  |
| 0x2727 | `GM_DELETE_DRIFTBOTTLE_REPLY` | 0x257C | 8 |  |  |  |
| 0x2728 | `GM_ENTER_ONLINE_BATTLE` | 0x2573 | 4 |  |  |  |
| 0x2729 | `GM_PERSONAL_VALUE` | 0x2572 | 16 |  |  |  |
| 0x272B | `GM_MODIFY_TRADE_TIME_CREDIT` | 0x2570 | 12 |  |  |  |

### NPC services

Message 0x25 asks an NPC for a service. The service number comes first in its
data. Only 1, 2, 4, 5, 6, 7 and 9 are implemented. At least these 109 exist, and a few more may be
missing:

0x01, 0x02, 0x03, 0x05, 0x06, 0x07, 0x08, 0x09, 0x0A, 0x0B, 0x0C, 0x0D, 0x0F, 0x11, 0x13, 0x15, 0x16, 0x17, 0x18, 0x1B, 0x1C, 0x1D, 0x1F, 0x21, 0x23, 0x24, 0x25, 0x26, 0x27, 0x28, 0x29, 0x2A, 0x2C, 0x2D, 0x2E, 0x2F, 0x30, 0x31, 0x32, 0x33, 0x34, 0x35, 0x36, 0x37, 0x38, 0x39, 0x3A, 0x3D, 0x3E, 0x3F, 0x42, 0x43, 0x45, 0x46, 0x47, 0x48, 0x49, 0x4A, 0x4B, 0x4D, 0x50, 0x51, 0x52, 0x54, 0x58, 0x59, 0x5A, 0x5C, 0x5D, 0x5E, 0x5F, 0x60, 0x61, 0x62, 0x63, 0x65, 0x66, 0x67, 0x68, 0x69, 0x6A, 0x6E, 0x70, 0x71, 0x72, 0x73, 0x76, 0x77, 0x78, 0x79, 0x7A, 0x7B, 0x7C, 0x7D, 0x7E, 0x7F, 0x80, 0x81, 0x82, 0x83, 0x84, 0x85, 0x86, 0x89, 0x8A, 0x8B, 0x8C, 0x8D, 0x8F
