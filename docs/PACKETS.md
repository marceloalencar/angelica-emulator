# Packets

Every packet type found in the 1.8.7 client (`element/x64/elementclient_64.exe`),
and which of them AngelEmu implements.

| Kind | In the client | Implemented |
|---|---|---|
| [Packets](#packets-1) | 651 | 65 |
| [Game messages from the server](#game-messages-from-the-server) | 636 | 101 |
| [Game messages from the client](#game-messages-from-the-client) | 319 | 39 |

"Implemented" means that AngelEmu reads or sends it, not that the feature is
complete. In the tables:

- An empty **AngelEmu** column means not implemented.
- **Always empty**: AngelEmu only answers that there is nothing, such as no mail.
- **No answer**: the official server did not answer it in the recorded sessions, so
  neither does AngelEmu.
- **Not confirmed**: written, but not tried with the real client.
- **Recorded**: seen in sessions recorded on an official server. The ones that
  are recorded but not implemented are good candidates to do next.

## Packets

The outer layer: a number, a length and a body. The names are the client's own
class names. `_Re` is the reply to the packet with the same name.

**Accepted in** tells when the client accepts the packet from the server: during
the login, in the character list or in the world. At any other time the client
disconnects. Empty means that it never accepts it: the client only sends it, or
does not use it.

An asterisk (*) marks a name deduced from the packet's position, right after its
request, or from its use. `?` means that the name was not found.

The anti-cheat packets (`ACReport`, `ACRemoteCode` and `ACQuestion`) are left out
of AngelEmu on purpose.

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
| 0xE6 | `FriendExtList` | world | server |  |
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
| 0x3C3 | `AutoTeamSetGoal_Re` | world | server |  |
| 0x3C8 | `AutoTeamPlayerLeave` | world | server |  |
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
| 0x1100 | `SysAuctionList_Re` | world | server |  |
| 0x1101 | `SysAuctionGetItem` |  |  |  |
| 0x1102 | `SysAuctionGetItem_Re` | world |  |  |
| 0x1103 | `SysAuctionAccount` |  |  |  |
| 0x1104 | `SysAuctionAccount_Re` | world | server |  |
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
| 0x12C4 | `FactionOPRequest` |  | client |  |
| 0x12C5 | `FactionOPRequest_Re` | world |  |  |
| 0x12CC | `FactionAcceptJoin` |  |  |  |
| 0x12CD | `FactionInviteJoin` | world |  |  |
| 0x12CE | `GetFactionBaseInfo` |  | client |  |
| 0x12CF | `GetFactionBaseInfo_Re` | world | server |  |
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
| 0x1389 | `ACReport` |  | client |  |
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
| 0x1517 | `HomeBrowseInfoQuery` | world | client |  |
| 0x1518 | `HomeResourceFactoryStorage` | world |  |  |
| 0x1519 | `HomeResourceFactoryUpgrade` | world |  |  |
| 0x151A | `HomeResourceProduce` |  |  |  |
| 0x151B | `HomeResourceProduceCancel` | world |  |  |
| 0x151C | `HomeResourceGetInfo` | world |  |  |
| 0x151D | `HomeResourceHarvest` | world |  |  |
| 0x151E | `HomeUpgrade` | world |  |  |
| 0x151F | `HomeMapUnlock` | world |  |  |
| 0x1521 | `HomeEditRes` | world |  |  |
| 0x1522 | ? | world | server |  |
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
| 0x1901 | `QueryIllustrationInfo` | world | server |  |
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
are the `?` above: `ApprenticeQuery_Re`, `ArenaTeamDataNotify`, `FactionExtraClientNotify`, `HomeBrief`, `HomeBrowseInfoQuery_Re`, `HomeDetail`, `LDBattleRoomState`, `MasterQuery_Re`, `RedEnvelopeDataUpdate`, `RedEnvelopeDeliver_Re`, `RedEnvelopeTakeLeft_Re`, `SSOGetTicket`.

## Game messages from the server

They travel inside packet 0x00 and carry what happens in the world. The client
does not have names for them, only numbers. The names below are AngelEmu's.

**Size** is in bytes, without the message number. **Used** tells if the client
does something with the message.

| Id | Size | Used | Recorded | Name in AngelEmu | AngelEmu |
|---|---|---|---|---|---|
| 0x00 | varies | yes |  |  |  |
| 0x01 |  | no |  |  |  |
| 0x02 |  | no |  |  |  |
| 0x03 |  | no |  |  |  |
| 0x04 | varies | yes | yes | `CharactersNearbyData` | **Sends, not confirmed** |
| 0x05 |  | no |  |  |  |
| 0x06 |  | no |  |  |  |
| 0x07 |  | no |  |  |  |
| 0x08 | varies | yes | yes | `OwnCharacterData` | **Sends** |
| 0x09 | varies | yes | yes | `NpcsNearbyData` | **Sends, not confirmed** |
| 0x0A | varies | yes | yes | `ItemsNearbyData` | **Sends, not confirmed** |
| 0x0B | varies | yes | yes | `NpcAppearedData` | **Sends, not confirmed** |
| 0x0C | varies | yes | yes | `CharacterAppearedData` | **Sends, not confirmed** |
| 0x0D | 4 | yes | yes | `CharacterDisappearedData` | **Sends, not confirmed** |
| 0x0E | 20 | yes | yes | `OwnPlaceData` | **Sends** |
| 0x0F | 21 | yes | yes | `CharacterMovedData` | **Sends, not confirmed** |
| 0x10 | varies | yes | yes |  |  |
| 0x11 | varies | yes | yes |  |  |
| 0x12 | varies | yes | yes | `ItemAppearedData` | **Sends, not confirmed** |
| 0x13 | 4 | yes |  |  |  |
| 0x14 | 8 | yes | yes | `NpcDiedData` | **Sends, not confirmed** |
| 0x15 | 4 | yes | yes |  |  |
| 0x16 |  | no |  |  |  |
| 0x17 | 4 | yes | yes | `AttackStoppedData` | **Sends, not confirmed** |
| 0x18 | 17 | yes | yes | `AttackResultData` | **Sends, not confirmed** |
| 0x19 | 4 | yes | yes |  |  |
| 0x1A | 18 | yes | yes | `OwnDamageData` | **Sends, not confirmed** |
| 0x1B | 8 | yes |  | `CharacterDiedData` | **Sends, not confirmed** |
| 0x1C | 16 | yes |  | `OwnDeathData` | **Sends, not confirmed** |
| 0x1D | 18 | yes |  | `CharacterRevivedData` | **Sends, not confirmed** |
| 0x1E | 5 | yes | yes | `MoneyPickedUpData` | **Sends, not confirmed** |
| 0x1F | 22 | yes | yes | `ItemReceivedData` | **Sends, not confirmed** |
| 0x20 | 40 | yes | yes | `CharacterStatusData` | **Sends, not confirmed** |
| 0x21 | 24 | yes | yes | `NpcStatusData` | **Sends, not confirmed** |
| 0x22 | varies | yes | yes | `ManyDisappearedData` | **Sends, not confirmed** |
| 0x23 | 20 | yes | yes | `CharacterStoppedData` | **Sends, not confirmed** |
| 0x24 | 8 | yes | yes | `ExperienceGainedData` | **Sends, not confirmed** |
| 0x25 | 4 | yes | yes | `LevelUpData` | **Sends, not confirmed** |
| 0x26 | 44 | yes | yes | `OwnStatusData` | **Sends** |
| 0x27 | varies | yes | yes | `TargetClearedData` | **Sends, not confirmed** |
| 0x28 | varies | yes | yes | `ItemDetailsData` | **Sends, not confirmed** |
| 0x29 | 2 | yes |  |  |  |
| 0x2A | varies | yes | yes |  |  |
| 0x2B | varies | yes | yes | `BagData` | **Sends** |
| 0x2C | 2 | yes |  | `ItemsExchangedData` | **Sends, not confirmed** |
| 0x2D | 6 | yes |  | `ItemMovedData` | **Sends, not confirmed** |
| 0x2E | 11 | yes | yes | `ItemLostData` | **Sends, not confirmed** |
| 0x2F | 2 | yes |  | `EquipmentExchangedData` | **Sends, not confirmed** |
| 0x30 | 10 | yes | yes | `ItemEquippedData` | **Sends, not confirmed** |
| 0x31 | 6 | yes |  |  |  |
| 0x32 | 460 | yes | yes | `OwnPropertiesData` | **Sends** |
| 0x33 | 20 | yes | yes | `AttributesAddedData` | **Sends, not confirmed** |
| 0x34 | 4 | yes | yes | `TargetSelectedData` | **Sends, not confirmed** |
| 0x35 | 40 | yes |  |  |  |
| 0x36 | 20 | yes | yes | `OwnSpeedData` | **Sends** |
| 0x37 | 72 | yes |  |  |  |
| 0x38 | 32 | yes |  |  |  |
| 0x39 | 10 | yes |  |  |  |
| 0x3A | 4 | yes |  |  |  |
| 0x3B | 6 | yes |  |  |  |
| 0x3C | 10 | yes |  |  |  |
| 0x3D | 6 | yes |  |  |  |
| 0x3E | 4 | yes |  |  |  |
| 0x3F | 4 | no |  |  |  |
| 0x40 | varies | yes |  |  |  |
| 0x41 | 21 | yes |  |  |  |
| 0x42 | varies | yes | yes | `EquipmentData` | **Sends** |
| 0x43 | varies | yes | yes |  |  |
| 0x44 | 2 | yes |  |  |  |
| 0x45 | 12 | yes |  |  |  |
| 0x46 | 4 | yes | yes | `NpcGreetingData` | **Sends, not confirmed** |
| 0x47 | varies | yes |  |  |  |
| 0x48 | varies | yes | yes | `ItemsPurchasedData` | **Sends, not confirmed** |
| 0x49 | 22 | yes |  | `ItemSoldData` | **Sends, not confirmed** |
| 0x4A | 4 | yes |  |  |  |
| 0x4B | 6 | yes |  |  |  |
| 0x4C |  | no |  |  |  |
| 0x4D | 4 | yes |  |  |  |
| 0x4E | 4 | yes |  |  |  |
| 0x4F | 8 | yes |  |  |  |
| 0x50 | 4 | yes |  |  |  |
| 0x51 | 18 | yes |  |  |  |
| 0x52 | 16 | yes | yes | `MoneyData` | **Sends** |
| 0x53 | 1 | yes | yes | `AttackMadeData` | **Sends, not confirmed** |
| 0x54 | 7 | yes | yes | `AttackStartedData` | **Sends, not confirmed** |
| 0x55 | 15 | yes | yes | `SkillCastData` | **Sends, not confirmed** |
| 0x56 | 4 | yes |  | `SkillInterruptedData` | **Sends, not confirmed** |
| 0x57 | 1 | yes |  | `OwnSkillInterruptedData` | **Sends, not confirmed** |
| 0x58 | varies | yes | yes | `OwnSkillCompletedData` | **Sends, not confirmed** |
| 0x59 |  | no |  |  |  |
| 0x5A | varies | yes | yes | `SkillsData` | **Sends** |
| 0x5B | 8 | yes | yes | `ItemUsedData` | **Sends, not confirmed** |
| 0x5C | 2 | yes |  |  |  |
| 0x5D | 6 | yes |  |  |  |
| 0x5E | 4 | yes | yes | `SpiritSpentData` | **Sends, not confirmed** |
| 0x5F | 8 | yes | yes | `SkillLearnedData` | **Sends, not confirmed** |
| 0x60 | 4 | yes | yes | `FlightStartedData` | **Sends, not confirmed** |
| 0x61 | 4 | yes | yes | `FlightEndedData` | **Sends, not confirmed** |
| 0x62 | 6 | yes |  |  |  |
| 0x63 | 23 | yes |  |  |  |
| 0x64 | 8 | yes |  |  |  |
| 0x65 | 14 | yes |  |  |  |
| 0x66 | varies | yes |  |  |  |
| 0x67 | 6 | yes |  |  |  |
| 0x68 | varies | yes |  |  |  |
| 0x69 | varies | yes | yes | `QuestsData` | **Sends** |
| 0x6A | varies | yes | yes | `QuestChangedData` | **Sends** |
| 0x6B | 10 | yes |  |  |  |
| 0x6C | 4 | yes |  |  |  |
| 0x6D | 8 | yes |  |  |  |
| 0x6E | 14 | yes |  |  |  |
| 0x6F | 4 | yes | yes | `CharacterSatDownData` | **Sends, not confirmed** |
| 0x70 | 4 | yes | yes | `CharacterStoodUpData` | **Sends, not confirmed** |
| 0x71 | 6 | yes | yes | `EmoteData` | **Sends, not confirmed** |
| 0x72 | 12 | yes | yes | `ServerTimeData` | **Sends** |
| 0x73 | 16 | yes |  |  |  |
| 0x74 | 1 | yes |  |  |  |
| 0x75 | 4 | yes |  |  |  |
| 0x76 | 5 | yes |  |  |  |
| 0x77 | 4 | yes |  |  |  |
| 0x78 | 21 | yes |  |  |  |
| 0x79 | 13 | yes |  |  |  |
| 0x7A | 12 | yes | yes | `EffectDamageData` | **Sends, not confirmed** |
| 0x7B | varies | yes | yes | `OwnSkillFinishedData` | **Sends, not confirmed** |
| 0x7C | 40 | yes | yes | `VisibleEffectsData` | **Sends** |
| 0x7D | varies | yes | yes | `BuffsData` | **Sends** |
| 0x7E | 9 | yes |  |  |  |
| 0x7F | 4 | yes |  |  |  |
| 0x80 | 1 | yes |  |  |  |
| 0x81 | 1 | yes | yes |  |  |
| 0x82 | 7 | yes |  |  |  |
| 0x83 | 1 | yes |  |  |  |
| 0x84 | 5 | yes |  |  |  |
| 0x85 | 3 | yes |  |  |  |
| 0x86 | 7 | yes |  |  |  |
| 0x87 | 3 | yes |  |  |  |
| 0x88 | 7 | yes |  |  |  |
| 0x89 | 7 | yes |  |  |  |
| 0x8A | 9 | yes |  |  |  |
| 0x8B | 19 | yes | yes | `SupportResultData` | **Sends** |
| 0x8C | 13 | yes |  |  |  |
| 0x8D | 5 | yes | yes |  |  |
| 0x8E | 22 | yes | yes | `SkillResultData` | **Sends, not confirmed** |
| 0x8F | 26 | yes | yes | `SkillHitSeenData` | **Sends, not confirmed** |
| 0x90 | 23 | yes | yes | `OwnSkillDamageData` | **Sends, not confirmed** |
| 0x91 | 12 | yes |  |  |  |
| 0x92 | 4 | yes |  |  |  |
| 0x93 | 5 | yes | yes |  |  |
| 0x94 | 4 | yes |  |  |  |
| 0x95 | 6 | yes |  |  |  |
| 0x96 | 6 | yes |  |  |  |
| 0x97 | 10 | yes |  |  |  |
| 0x98 | 8 | yes | yes | `ItemTakenData` | **Sends, not confirmed** |
| 0x99 | 17 | yes |  |  |  |
| 0x9A | varies | yes |  |  |  |
| 0x9B | varies | yes |  |  |  |
| 0x9C | 18 | yes | yes | `QuestItemReceivedData` | **Sends, not confirmed** |
| 0x9D | 8 | yes | yes | `ReputationGainedData` | **Sends, not confirmed** |
| 0x9E | 8 | yes | yes | `QuestExperienceData` | **Sends** |
| 0x9F | 12 | yes | yes | `QuestMoneyData` | **Sends** |
| 0xA0 | 8 | yes | yes |  |  |
| 0xA1 | 4 | yes | yes | `ReputationData` | **Sends, not confirmed** |
| 0xA2 | 2 | yes |  |  |  |
| 0xA3 | 9 | yes |  |  |  |
| 0xA4 | 4 | yes | yes |  |  |
| 0xA5 | 4 | yes | yes | `CharacterLeftData` | **Sends** |
| 0xA6 | varies | yes |  |  |  |
| 0xA7 | varies | yes |  |  |  |
| 0xA8 | 4 | yes |  |  |  |
| 0xA9 | varies | yes |  |  |  |
| 0xAA | 4 | yes |  |  |  |
| 0xAB | varies | yes | yes |  |  |
| 0xAC | 5 | yes |  |  |  |
| 0xAD | 21 | yes |  |  |  |
| 0xAE | 5 | yes |  |  |  |
| 0xAF | 1 | yes |  |  |  |
| 0xB0 | 1 | yes |  |  |  |
| 0xB1 | 14 | yes | yes | `PositionCorrectedData` | **Sends, not confirmed** |
| 0xB2 | 13 | yes | yes | `InstantSkillCastData` | **Sends** |
| 0xB3 | 2 | yes |  |  |  |
| 0xB4 | varies | yes | yes | `TeleportPointsData` | **Sends** |
| 0xB5 | 3 | yes | yes | `SlotUnlockedData` | **Sends, not confirmed** |
| 0xB6 | 4 | no |  |  |  |
| 0xB7 | 5 | yes | yes |  |  |
| 0xB8 | 5 | yes | yes |  |  |
| 0xB9 | 8 | yes | yes |  |  |
| 0xBA | varies | yes | yes |  |  |
| 0xBB | 8 | yes |  |  |  |
| 0xBC | varies | yes |  |  |  |
| 0xBD | 8 | yes |  |  |  |
| 0xBE | varies | yes |  |  |  |
| 0xBF | 14 | yes |  |  |  |
| 0xC0 | 6 | yes |  |  |  |
| 0xC1 | 1 | yes |  |  |  |
| 0xC2 | 4 | yes |  |  |  |
| 0xC3 | 6 | yes |  |  |  |
| 0xC4 | 6 | yes |  |  |  |
| 0xC5 | 4 | yes |  |  |  |
| 0xC6 | 8 | yes | yes | `CooldownData` | **Sends** |
| 0xC7 | 8 | yes |  |  |  |
| 0xC8 | 9 | yes |  |  |  |
| 0xC9 | 2 | yes |  |  |  |
| 0xCA | 2 | yes |  |  |  |
| 0xCB | 6 | yes |  |  |  |
| 0xCC | 27 | yes |  |  |  |
| 0xCD | 2 | yes |  |  |  |
| 0xCE | 24 | yes | yes |  |  |
| 0xCF | 1 | yes |  |  |  |
| 0xD0 | 6 | yes | yes |  |  |
| 0xD1 | 8 | yes |  |  |  |
| 0xD2 | 4 | yes |  |  |  |
| 0xD3 | 5 | yes |  |  |  |
| 0xD4 | 8 | yes | yes |  |  |
| 0xD5 | 4 | yes | yes |  |  |
| 0xD6 | 4 | yes |  |  |  |
| 0xD7 | 8 | yes |  |  |  |
| 0xD8 | 8 | yes |  |  |  |
| 0xD9 | 4 | yes |  |  |  |
| 0xDA | 4 | yes |  |  |  |
| 0xDB | 4 | yes |  |  |  |
| 0xDC | 9 | yes |  |  |  |
| 0xDD | 8 | yes |  |  |  |
| 0xDE | 8 | yes |  |  |  |
| 0xDF | 12 | yes |  |  |  |
| 0xE0 | 12 | yes |  |  |  |
| 0xE1 | 44 | yes |  |  |  |
| 0xE2 | 4 | yes |  |  |  |
| 0xE3 | 10 | yes | yes | `MountedData` | **Sends, not confirmed** |
| 0xE4 | varies | yes | yes | `InspectedCharacterData` | **Sends, not confirmed** |
| 0xE5 | 4 | yes |  |  |  |
| 0xE6 | 4 | yes |  |  |  |
| 0xE7 | 196 | yes | yes | `PetAddedData` | **Sends, not confirmed** |
| 0xE8 | 8 | yes |  | `PetRemovedData` | **Sends, not confirmed** |
| 0xE9 | 16 | yes | yes | `PetSummonedData` | **Sends, not confirmed** |
| 0xEA | 9 | yes | yes | `PetRecalledData` | **Sends, not confirmed** |
| 0xEB | 16 | yes | yes | `PetSummoningData` | **Sends, not confirmed** |
| 0xEC | varies | yes | yes | `PetActionEndedData` | **Sends, not confirmed** |
| 0xED | 12 | yes |  |  |  |
| 0xEE | 16 | yes |  |  |  |
| 0xEF | varies | yes | yes | `PetsData` | **Sends, not confirmed** |
| 0xF0 | 4 | yes | yes | `PetCapacityData` | **Sends, not confirmed** |
| 0xF1 | 8 | yes |  |  |  |
| 0xF2 | 8 | yes |  |  |  |
| 0xF3 | 12 | yes |  |  |  |
| 0xF4 | 8 | yes |  |  |  |
| 0xF5 | 4 | yes |  |  |  |
| 0xF6 | 16 | yes |  |  |  |
| 0xF7 | 4 | yes |  |  |  |
| 0xF8 | 8 | yes |  |  |  |
| 0xF9 | 24 | yes |  |  |  |
| 0xFA | 2 | yes |  |  |  |
| 0xFB | 4 | yes |  |  |  |
| 0xFC | 12 | yes |  |  |  |
| 0xFD | 4 | yes | yes |  |  |
| 0xFE | 6 | yes |  |  |  |
| 0xFF | 4 | yes |  |  |  |
| 0x100 | 1 | yes | yes |  |  |
| 0x101 | 18 | yes |  |  |  |
| 0x102 | varies | yes |  |  |  |
| 0x103 | varies | yes |  |  |  |
| 0x104 | 8 | yes |  |  |  |
| 0x105 | 10 | yes | yes |  |  |
| 0x106 | 12 | yes | yes | `GenieEnergyData` | **Sends, not confirmed** |
| 0x107 | 8 | yes | yes |  |  |
| 0x108 | 4 | yes | yes |  |  |
| 0x109 | 16 | yes | yes | `GenieLevelUpData` | **Sends, not confirmed** |
| 0x10A | varies | yes |  |  |  |
| 0x10B | varies | yes | yes |  |  |
| 0x10C | 5 | yes |  |  |  |
| 0x10D | 13 | yes | yes |  |  |
| 0x10E | varies | yes | yes |  |  |
| 0x10F | 3 | yes |  |  |  |
| 0x110 | 4 | yes | yes | `GenieLevelUpSeenData` | **Sends, not confirmed** |
| 0x111 | 128 | yes |  |  |  |
| 0x112 | 15 | yes |  |  |  |
| 0x113 | 13 | yes |  |  |  |
| 0x114 | 3 | yes |  |  |  |
| 0x115 | varies | yes | yes | `AllDataSent` | **Sends** |
| 0x116 | 8 | yes |  |  |  |
| 0x117 | 8 | yes |  |  |  |
| 0x118 | 4 | yes | yes |  |  |
| 0x119 | varies | yes |  |  |  |
| 0x11A | 3 | yes |  |  |  |
| 0x11B | 4 | yes | yes | `GenieExperienceData` | **Sends, not confirmed** |
| 0x11C | 20 | yes |  |  |  |
| 0x11D | varies | yes |  |  |  |
| 0x11E | 8 | yes | yes |  |  |
| 0x11F | 17 | yes | yes |  |  |
| 0x120 | 8 | yes | yes |  |  |
| 0x121 | varies | yes |  |  |  |
| 0x122 | 4 | yes |  |  |  |
| 0x123 | 4 | yes | yes | `PingData` | **Sends** |
| 0x124 | 24 | yes |  |  |  |
| 0x125 | 12 | yes |  |  |  |
| 0x126 | 5 | yes |  |  |  |
| 0x127 | 24 | yes |  |  |  |
| 0x128 | 172 | yes |  |  |  |
| 0x129 | 12 | yes |  |  |  |
| 0x12A | varies | yes |  |  |  |
| 0x12B | 12 | yes |  |  |  |
| 0x12C | varies | yes | yes |  |  |
| 0x12D | 12 | yes |  |  |  |
| 0x12E | varies | yes |  |  |  |
| 0x12F | varies | yes | yes | `AnimationStartedData` | **Sends, not confirmed** |
| 0x130 | 4 | yes | yes | `AnimationStoppedData` | **Sends, not confirmed** |
| 0x131 | 9 | yes |  |  |  |
| 0x132 | 5 | yes |  |  |  |
| 0x133 | 9 | yes |  |  |  |
| 0x134 | 5 | yes |  |  |  |
| 0x135 | 8 | yes |  |  |  |
| 0x136 | varies | yes |  |  |  |
| 0x137 | 4 | yes |  |  |  |
| 0x138 | varies | yes |  |  |  |
| 0x139 | 8 | yes |  |  |  |
| 0x13A | varies | yes |  |  |  |
| 0x13B | 4 | yes |  |  |  |
| 0x13C | varies | yes |  |  |  |
| 0x13D | 5 | yes |  |  |  |
| 0x13E | 19 | yes |  |  |  |
| 0x13F | 5 | yes |  |  |  |
| 0x140 | varies | yes |  |  |  |
| 0x141 | varies | yes | yes |  |  |
| 0x142 | 8 | yes |  |  |  |
| 0x143 | 12 | yes |  |  |  |
| 0x144 | varies | yes |  |  |  |
| 0x145 | 9 | yes |  |  |  |
| 0x146 | 9 | yes |  |  |  |
| 0x147 | 8 | yes |  |  |  |
| 0x148 | varies | yes |  |  |  |
| 0x149 | varies | yes | yes |  |  |
| 0x14A | 5 | yes |  |  |  |
| 0x14B | 10 | yes | yes |  |  |
| 0x14C | 1 | yes |  |  |  |
| 0x14D | 4 | yes | yes |  |  |
| 0x14E | 8 | yes |  |  |  |
| 0x14F | 20 | yes |  |  |  |
| 0x150 | 4 | yes |  |  |  |
| 0x151 | 16 | yes |  |  |  |
| 0x152 | 4 | yes |  |  |  |
| 0x153 | 17 | yes |  |  |  |
| 0x154 | 1 | yes |  |  |  |
| 0x155 | 24 | yes |  |  |  |
| 0x156 | 5 | yes |  |  |  |
| 0x157 | 2 | yes |  |  |  |
| 0x158 | 8 | yes |  |  |  |
| 0x159 | 1 | yes |  |  |  |
| 0x15A | 5 | yes | yes |  |  |
| 0x15B | 8 | yes |  |  |  |
| 0x15C | 32 | yes |  |  |  |
| 0x15D | 4 | yes |  |  |  |
| 0x15E | 4 | yes |  |  |  |
| 0x15F | 8 | yes |  |  |  |
| 0x160 | 16 | yes |  |  |  |
| 0x161 | 4 | yes |  |  |  |
| 0x162 | 11 | yes |  |  |  |
| 0x163 | 5 | yes | yes |  |  |
| 0x164 | 5 | yes |  |  |  |
| 0x165 | 36 | yes | yes |  |  |
| 0x166 | 8 | yes |  |  |  |
| 0x167 | varies | yes |  |  |  |
| 0x168 | 20 | yes |  |  |  |
| 0x169 | 32 | yes |  |  |  |
| 0x16A | 8 | yes |  |  |  |
| 0x16B | varies | yes | yes |  |  |
| 0x16C | 6 | yes |  |  |  |
| 0x16D | 7 | yes |  |  |  |
| 0x16E | 18 | yes | yes |  |  |
| 0x16F | varies | yes | yes |  |  |
| 0x170 | 8 | yes |  |  |  |
| 0x171 | varies | yes | yes |  |  |
| 0x172 | 1 | yes |  |  |  |
| 0x173 | varies | yes | yes | `WorldValuesData` | **Sends** |
| 0x174 | 32 | yes |  |  |  |
| 0x175 | 12 | yes | yes |  |  |
| 0x176 | 5 | yes |  |  |  |
| 0x177 | 12 | yes |  |  |  |
| 0x178 | 16 | yes |  |  |  |
| 0x179 | 8 | yes |  |  |  |
| 0x17A | 8 | yes | yes |  |  |
| 0x17B | varies | yes | yes |  |  |
| 0x17C | 4 | yes |  |  |  |
| 0x17D | varies | yes | yes |  |  |
| 0x17E | 12 | yes |  |  |  |
| 0x17F | 5 | yes | yes |  |  |
| 0x180 | varies | yes |  |  |  |
| 0x181 | varies | yes |  |  |  |
| 0x182 | 25 | yes |  |  |  |
| 0x183 | 5 | yes |  |  |  |
| 0x184 | varies | yes | yes |  |  |
| 0x185 | varies | yes |  |  |  |
| 0x186 | varies | yes | yes |  |  |
| 0x187 | 8 | yes |  |  |  |
| 0x188 | 12 | yes |  |  |  |
| 0x189 | varies | yes |  |  |  |
| 0x18A | 20 | yes |  |  |  |
| 0x18B | 8 | yes |  |  |  |
| 0x18C | 4 | yes |  |  |  |
| 0x18D | 5 | yes | yes |  |  |
| 0x18E | 20 | yes |  |  |  |
| 0x18F | varies | yes | yes |  |  |
| 0x190 | 20 | yes |  |  |  |
| 0x191 | 5 | yes |  |  |  |
| 0x192 | varies | yes |  |  |  |
| 0x193 | 28 | yes |  |  |  |
| 0x194 | 8 | yes |  |  |  |
| 0x195 | 8 | yes |  |  |  |
| 0x196 | 4 | yes |  |  |  |
| 0x197 | varies | yes |  |  |  |
| 0x198 | varies | yes |  |  |  |
| 0x199 | varies | yes |  |  |  |
| 0x19A | 8 | yes |  |  |  |
| 0x19B | 8 | yes |  |  |  |
| 0x19C | 4 | yes |  |  |  |
| 0x19D | 8 | yes |  |  |  |
| 0x19E | 8 | yes |  |  |  |
| 0x19F | varies | yes |  |  |  |
| 0x1A0 | 52 | yes |  |  |  |
| 0x1A1 | 4 | yes |  |  |  |
| 0x1A2 | 36 | yes |  |  |  |
| 0x1A3 | 5 | yes | yes |  |  |
| 0x1A4 | varies | yes | yes |  |  |
| 0x1A5 | varies | yes | yes |  |  |
| 0x1A6 | 4 | yes |  |  |  |
| 0x1A7 | 8 | yes | yes |  |  |
| 0x1A8 | varies | yes | yes |  |  |
| 0x1A9 | 20 | yes |  |  |  |
| 0x1AA | 8 | yes |  |  |  |
| 0x1AB | 76 | yes | yes |  |  |
| 0x1AC | 12 | yes |  |  |  |
| 0x1AD | 8 | yes |  |  |  |
| 0x1AE | varies | yes |  |  |  |
| 0x1AF | 4 | yes |  |  |  |
| 0x1B0 | 12 | yes | yes |  |  |
| 0x1B1 | varies | yes | yes |  |  |
| 0x1B2 | varies | yes | yes |  |  |
| 0x1B3 | varies | yes |  |  |  |
| 0x1B4 | varies | yes |  |  |  |
| 0x1B5 | 68 | yes |  |  |  |
| 0x1B6 | 4 | no |  |  |  |
| 0x1B7 | varies | yes | yes |  |  |
| 0x1B8 | 9 | yes | yes |  |  |
| 0x1B9 | 8 | yes |  |  |  |
| 0x1BA | 92 | yes |  |  |  |
| 0x1BB | varies | yes |  |  |  |
| 0x1BC | 12 | yes | yes |  |  |
| 0x1BD | varies | yes | yes |  |  |
| 0x1BE | varies | yes |  |  |  |
| 0x1BF | 37 | yes |  |  |  |
| 0x1C0 | varies | yes |  |  |  |
| 0x1C1 | varies | yes |  |  |  |
| 0x1C2 | 12 | yes |  |  |  |
| 0x1C3 | 32 | yes |  |  |  |
| 0x1C4 | 8 | yes |  |  |  |
| 0x1C5 | 24 | yes |  |  |  |
| 0x1C6 | 20 | yes |  |  |  |
| 0x1C7 | 1 | yes | yes |  |  |
| 0x1C8 | 12 | yes |  |  |  |
| 0x1C9 | 16 | yes |  |  |  |
| 0x1CA | 16 | yes |  |  |  |
| 0x1CB | varies | yes |  |  |  |
| 0x1CC | 8 | yes |  |  |  |
| 0x1CD | 12 | yes |  |  |  |
| 0x1CE | 8 | yes |  |  |  |
| 0x1CF | 136 | yes |  |  |  |
| 0x1D0 | 8 | yes |  |  |  |
| 0x1D1 | 4 | yes |  |  |  |
| 0x1D2 | 4 | yes |  |  |  |
| 0x1D3 | 3 | yes |  |  |  |
| 0x1D4 | varies | yes |  |  |  |
| 0x1D5 | varies | yes |  |  |  |
| 0x1D6 | varies | yes |  |  |  |
| 0x1D7 | varies | yes |  |  |  |
| 0x1D8 | 8 | yes |  |  |  |
| 0x1D9 | varies | yes |  |  |  |
| 0x1DA | varies | yes |  |  |  |
| 0x1DB | 12 | yes |  |  |  |
| 0x1DC | 4 | yes | yes |  |  |
| 0x1DD | 4 | yes |  |  |  |
| 0x1DE | varies | yes |  |  |  |
| 0x1DF | varies | yes |  |  |  |
| 0x1E0 | 8 | yes | yes |  |  |
| 0x1E1 | 1 | yes |  |  |  |
| 0x1E2 | 2 | yes |  |  |  |
| 0x1E3 | varies | yes |  |  |  |
| 0x1E4 | 1 | yes |  |  |  |
| 0x1E5 | varies | yes |  |  |  |
| 0x1E6 | 12 | yes |  |  |  |
| 0x1E7 | 4 | yes | yes |  |  |
| 0x1E8 | 8 | yes |  |  |  |
| 0x1E9 | 4 | yes |  |  |  |
| 0x1EA | 12 | yes |  |  |  |
| 0x1EB | 88 | yes |  |  |  |
| 0x1EC | 12 | yes |  |  |  |
| 0x1ED | varies | yes |  |  |  |
| 0x1EE | 4 | yes |  |  |  |
| 0x1EF | varies | yes |  |  |  |
| 0x1F0 | 8 | yes |  |  |  |
| 0x1F1 | varies | yes |  |  |  |
| 0x1F2 | 4 | yes |  |  |  |
| 0x1F3 | 4 | yes |  |  |  |
| 0x1F4 | 6 | yes | yes |  |  |
| 0x1F5 | 8 | yes |  |  |  |
| 0x1F6 | 8 | yes |  |  |  |
| 0x1F7 | 32 | yes | yes |  |  |
| 0x1F8 | varies | yes | yes |  |  |
| 0x1F9 | varies | yes | yes |  |  |
| 0x1FA | 16 | yes |  |  |  |
| 0x1FB | 100 | yes | yes |  |  |
| 0x1FC | varies | yes | yes |  |  |
| 0x1FD | 16 | yes |  |  |  |
| 0x1FE | varies | yes |  |  |  |
| 0x1FF | varies | yes |  |  |  |
| 0x200 | 5 | yes |  |  |  |
| 0x201 | 4 | yes |  |  |  |
| 0x202 | 16 | yes | yes |  |  |
| 0x203 | 20 | yes |  |  |  |
| 0x204 | 12 | yes |  |  |  |
| 0x205 | 20 | yes |  |  |  |
| 0x206 | varies | yes |  |  |  |
| 0x207 | 4 | yes |  |  |  |
| 0x208 | varies | yes |  |  |  |
| 0x209 | varies | yes |  |  |  |
| 0x20A | 4 | yes | yes |  |  |
| 0x20B | varies | yes | yes |  |  |
| 0x20C | varies | yes |  |  |  |
| 0x20D | varies | yes |  |  |  |
| 0x20E | varies | yes | yes |  |  |
| 0x20F | 16 | yes |  |  |  |
| 0x210 | 16 | yes |  |  |  |
| 0x211 | varies | yes |  |  |  |
| 0x212 | varies | yes | yes |  |  |
| 0x213 | varies | yes | yes |  |  |
| 0x214 | 12 | yes |  |  |  |
| 0x215 | 28 | yes | yes |  |  |
| 0x216 | 16 | yes |  |  |  |
| 0x217 | 78 | yes | yes |  |  |
| 0x218 | 1 | yes |  |  |  |
| 0x219 | 2 | yes |  |  |  |
| 0x21A | varies | yes | yes |  |  |
| 0x21B | 68 | yes | yes |  |  |
| 0x21C | 40 | yes |  |  |  |
| 0x21D | 8 | yes |  |  |  |
| 0x21E | varies | yes | yes |  |  |
| 0x21F | 12 | yes |  |  |  |
| 0x220 | 12 | yes |  |  |  |
| 0x221 | varies | yes |  |  |  |
| 0x222 | 48 | yes |  |  |  |
| 0x223 | 12 | yes |  |  |  |
| 0x224 | 13 | yes |  |  |  |
| 0x225 | 9 | yes |  |  |  |
| 0x226 |  | no |  |  |  |
| 0x227 | varies | yes |  |  |  |
| 0x228 | varies | yes |  |  |  |
| 0x229 | 8 | yes |  |  |  |
| 0x22A | varies | yes |  |  |  |
| 0x22B | 8 | yes |  |  |  |
| 0x22C | varies | yes |  |  |  |
| 0x22D | 8 | yes |  |  |  |
| 0x22E | varies | yes | yes |  |  |
| 0x22F | varies | yes |  |  |  |
| 0x230 | 8 | yes |  |  |  |
| 0x231 | varies | yes |  |  |  |
| 0x232 | 16 | yes |  |  |  |
| 0x233 | 36 | yes |  |  |  |
| 0x234 | 16 | yes |  |  |  |
| 0x235 | 16 | yes |  |  |  |
| 0x236 | varies | yes |  |  |  |
| 0x237 | 24 | yes |  |  |  |
| 0x238 | 2 | yes |  |  |  |
| 0x239 | 1 | yes |  |  |  |
| 0x23A | varies | yes |  |  |  |
| 0x23B | 21 | yes |  |  |  |
| 0x23C | 5 | yes |  |  |  |
| 0x23D | 2 | yes |  |  |  |
| 0x23E | 3 | yes |  |  |  |
| 0x23F | 4 | yes |  |  |  |
| 0x240 | 128 | yes | yes |  |  |
| 0x241 | 8 | yes |  |  |  |
| 0x242 | 8 | yes |  |  |  |
| 0x243 | 8 | yes | yes |  |  |
| 0x244 | varies | yes | yes |  |  |
| 0x245 | 16 | yes |  |  |  |
| 0x246 | varies | yes | yes |  |  |
| 0x247 | 8 | yes |  |  |  |
| 0x248 | 4 | yes |  |  |  |
| 0x249 | 12 | yes |  |  |  |
| 0x24A | 25 | yes |  |  |  |
| 0x24B | varies | yes | yes |  |  |
| 0x24C | 4 | yes |  |  |  |
| 0x24D | 8 | yes |  |  |  |
| 0x24E | 8 | yes | yes |  |  |
| 0x24F | varies | yes | yes |  |  |
| 0x250 | 28 | yes |  |  |  |
| 0x251 | 5 | yes |  |  |  |
| 0x252 | varies | yes |  |  |  |
| 0x253 | 8 | yes |  |  |  |
| 0x254 | 5 | yes |  |  |  |
| 0x255 | 16 | yes |  |  |  |
| 0x256 | 12 | yes | yes |  |  |
| 0x257 | varies | yes | yes |  |  |
| 0x258 | varies | yes |  |  |  |
| 0x259 | 4 | yes |  |  |  |
| 0x25A | 20 | yes |  |  |  |
| 0x25B | 20 | yes | yes | `EffectSourceData` | **Sends, not confirmed** |
| 0x25C | 176 | yes |  |  |  |
| 0x25D | 20 | yes |  |  |  |
| 0x25E | varies | yes | yes |  |  |
| 0x25F | 4 | yes |  |  |  |
| 0x260 | 12 | yes |  |  |  |
| 0x261 | varies | yes |  |  |  |
| 0x262 | varies | yes |  |  |  |
| 0x263 | varies | yes | yes |  |  |
| 0x264 |  | no |  |  |  |
| 0x265 | varies | yes |  |  |  |
| 0x266 | varies | yes | yes |  |  |
| 0x267 | 8 | yes |  |  |  |
| 0x268 | 16 | yes |  |  |  |
| 0x269 | varies | yes | yes |  |  |
| 0x26A | varies | yes | yes |  |  |
| 0x26B | varies | yes | yes |  |  |
| 0x26C | 8 | yes |  |  |  |
| 0x26D | varies | yes |  |  |  |
| 0x26E | 4 | yes |  |  |  |
| 0x26F | 8 | yes |  |  |  |
| 0x270 | 5 | yes |  |  |  |
| 0x271 | varies | yes | yes |  |  |
| 0x272 | varies | yes | yes |  |  |
| 0x273 | 12 | yes |  |  |  |
| 0x274 | varies | yes |  |  |  |
| 0x275 | 8 | yes |  |  |  |
| 0x276 | 6 | yes |  |  |  |
| 0x277 | 8 | yes |  |  |  |
| 0x278 | 1 | yes |  |  |  |
| 0x279 | 8 | yes | yes |  |  |
| 0x27A | 8 | yes | yes |  |  |
| 0x27B | varies | yes | yes |  |  |
| 0x27C | 8 | yes |  |  |  |
| 0x27D | 12 | yes |  |  |  |
| 0x27E | 8 | yes |  |  |  |
| 0x27F | varies | yes |  |  |  |
| 0x280 | 16 | yes | yes |  |  |
| 0x281 | varies | yes |  |  |  |
| 0x282 | varies | yes | yes | `AllDataConfirmed` | **Sends** |
| 0x283 | varies | yes |  |  |  |
| 0x284 | varies | yes |  |  |  |
| 0x285 | 8 | yes |  |  |  |
| 0x286 | 4 | yes |  |  |  |
| 0x287 | varies | yes |  |  |  |
| 0x288 | varies | yes |  |  |  |
| 0x289 | 4 | yes |  |  |  |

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

| Id | In the log | Size | Recorded | Name in AngelEmu | AngelEmu |
|---|---|---|---|---|---|
| 0x00 | 0x25B | varies | yes | `Move` | **Receives** |
| 0x01 | 0x25A | 4 | yes | `Logout` | **Receives** |
| 0x02 | 0x259 | 4 | yes | `SelectTarget` | **Receives, not confirmed** |
| 0x03 | 0x258 | 1 | yes | `Attack` | **Receives, not confirmed** |
| 0x04 | 0x25F | 4 |  | `ReviveInTown` | **Receives, not confirmed** |
| 0x05 | 0x25E | 4 |  |  |  |
| 0x06 | 0x25D | 8 | yes | `PickUp` | **Receives, not confirmed** |
| 0x07 | 0x25C | 20 | yes | `StopMoving` | **Receives** |
| 0x08 | 0x253 | 0 | yes | `ClearTarget` | **Receives, not confirmed** |
| 0x09 | 0x252 | 2 | yes | `ItemDetails` | **Receives, not confirmed** |
| 0x0B | 0x250 | 1 |  | `BagDetails` | **Receives, not confirmed** |
| 0x0C | 0x257 | 2 |  | `ExchangeItems` | **Receives, not confirmed** |
| 0x0D | 0x256 | 6 |  | `MoveItem` | **Receives, not confirmed** |
| 0x0E | 0x255 | 5 |  | `DropItem` | **Receives, not confirmed** |
| 0x0F | 0x254 | 1 |  | `DropEquipment` | **Receives, not confirmed** |
| 0x10 | 0x24B | 2 |  | `ExchangeEquipment` | **Receives, not confirmed** |
| 0x11 | 0x24A | 2 | yes | `Equip` | **Receives, not confirmed** |
| 0x12 | 0x249 | 2 |  |  |  |
| 0x13 | 0x248 | 12 |  |  |  |
| 0x14 | 0x24F | 4 |  |  |  |
| 0x15 | 0x24E | 0 | yes | `OwnProperties` | **Receives, not confirmed** |
| 0x16 | 0x24D | 16 | yes | `AddAttributes` | **Receives, not confirmed** |
| 0x1B | 0x240 | 4 |  |  |  |
| 0x1C | 0x247 | 8 |  |  |  |
| 0x1D | 0x246 | 4 |  |  |  |
| 0x1E | 0x245 | 0 |  |  |  |
| 0x1F | 0x244 | 4 |  |  |  |
| 0x20 | 0x27B | varies |  |  |  |
| 0x21 | 0x27A | varies | yes | `Equipment` | **Receives** |
| 0x22 | 0x279 | 2 |  |  |  |
| 0x23 | 0x278 | 4 | yes | `Greet` | **Receives, not confirmed** |
| 0x24 | 0x27F | 4 |  |  |  |
| 0x25 | 0x27E | varies | yes | `NpcService` | **Receives, not confirmed** |
| 0x27 | 0x27C | 3 | yes | `AllData` | **Receives** |
| 0x28 | 0x273 | 11 | yes | `UseItem` | **Receives, not confirmed** |
| 0x29 | 0x272 | varies | yes | `CastSkill` | **Receives, not confirmed** |
| 0x2A | 0x271 | 0 | yes | `CancelAction` | **Receives, not confirmed** |
| 0x2B | 0x270 | 5 |  |  |  |
| 0x2C | 0x277 | 10 |  |  |  |
| 0x2D | 0x276 | 8 |  |  |  |
| 0x2E | 0x275 | 0 | yes | `SitDown` | **Receives, not confirmed** |
| 0x2F | 0x274 | 0 | yes | `StandUp` | **Receives, not confirmed** |
| 0x30 | 0x26B | 2 |  | `Emote` | **Receives, not confirmed** |
| 0x31 | 0x26A | varies | yes | `Quest` | **Receives, not confirmed** |
| 0x32 | 0x269 | 4 |  |  |  |
| 0x33 | 0x268 | 0 |  |  |  |
| 0x35 | 0x26E | varies | yes | `ItemsDetails` | **Receives, not confirmed** |
| 0x36 | 0x26D | 16 |  |  |  |
| 0x37 | 0x26C | 2 |  |  |  |
| 0x38 | 0x263 | 3 |  |  |  |
| 0x39 | 0x262 | 7 |  |  |  |
| 0x3A | 0x261 | 3 |  |  |  |
| 0x3B | 0x260 | 7 |  |  |  |
| 0x3C | 0x267 | 7 |  |  |  |
| 0x3D | 0x266 | 9 |  |  |  |
| 0x3E | 0x265 | 1 |  |  |  |
| 0x3F | 0x264 | 8 |  |  |  |
| 0x41 | 0x21A | 4 |  |  |  |
| 0x42 | 0x219 | 5 |  |  |  |
| 0x43 | 0x218 | varies |  |  |  |
| 0x44 | 0x21F | varies |  |  |  |
| 0x45 | 0x21E | 2 |  |  |  |
| 0x46 | 0x21D | 6 |  |  |  |
| 0x48 | 0x213 | 4 |  |  |  |
| 0x4B | 0x210 | 4 | yes |  |  |
| 0x4C | 0x217 | varies |  |  |  |
| 0x4D | 0x216 | 0 |  |  |  |
| 0x4E | 0x215 | varies | yes |  |  |
| 0x50 | 0x20B | varies | yes | `CastInstantSkill` | **Receives** |
| 0x52 | 0x209 | 0 |  |  |  |
| 0x53 | 0x208 | 0 |  |  |  |
| 0x54 | 0x20F | 0 |  |  |  |
| 0x55 | 0x20E | 0 |  |  |  |
| 0x56 | 0x20D | 8 |  |  |  |
| 0x57 | 0x20C | 4 |  |  |  |
| 0x58 | 0x203 | 0 |  |  |  |
| 0x59 | 0x202 | varies |  |  |  |
| 0x5A | 0x201 | 4 |  |  |  |
| 0x5B | 0x200 | 0 |  |  |  |
| 0x5C | 0x207 | 4 |  |  |  |
| 0x5D | 0x206 | 8 |  |  |  |
| 0x5E | 0x205 | 8 |  |  |  |
| 0x5F | 0x204 | 8 |  |  |  |
| 0x60 | 0x23B | 12 |  |  |  |
| 0x61 | 0x23A | 12 |  |  |  |
| 0x62 | 0x239 | 0 |  |  |  |
| 0x63 | 0x238 | 4 | yes | `Inspect` | **Receives, not confirmed** |
| 0x64 | 0x23F | 4 | yes | `SummonPet` | **Receives, not confirmed** |
| 0x65 | 0x23E | 0 |  | `RecallPet` | **Receives, not confirmed** |
| 0x66 | 0x23D | 4 |  | `BanishPet` | **Receives, not confirmed** |
| 0x67 | 0x23C | varies |  |  |  |
| 0x68 | 0x233 | varies |  |  |  |
| 0x69 | 0x232 | varies |  |  |  |
| 0x6A | 0x231 | varies |  |  |  |
| 0x6D | 0x236 | varies |  |  |  |
| 0x6E | 0x235 | 0 | yes |  |  |
| 0x6F | 0x234 | 8 |  |  |  |
| 0x70 | 0x22B | 10 |  |  |  |
| 0x71 | 0x22A | 5 |  |  |  |
| 0x72 | 0x229 | 1 |  |  |  |
| 0x73 | 0x228 | 1 |  |  |  |
| 0x74 | 0x22F | varies | yes |  |  |
| 0x75 | 0x22E | 5 |  |  |  |
| 0x76 | 0x22D | 4 | yes |  |  |
| 0x77 | 0x22C | 6 |  |  |  |
| 0x78 | 0x223 | varies | yes |  |  |
| 0x79 | 0x222 | 2 | yes |  |  |
| 0x7A | 0x221 | varies |  |  |  |
| 0x7B | 0x220 | 4 |  |  |  |
| 0x7C | 0x227 | 4 |  |  |  |
| 0x7D | 0x226 | 1 |  |  |  |
| 0x7E | 0x225 | varies |  |  |  |
| 0x7F | 0x224 | varies | yes |  |  |
| 0x80 | 0x2DB | 4 | yes | `Ping` | **Receives** |
| 0x81 | 0x2DA | 0 |  |  |  |
| 0x82 | 0x2D9 | 6 |  |  |  |
| 0x83 | 0x2D8 | 0 |  |  |  |
| 0x84 | 0x2DF | 1 |  |  |  |
| 0x85 | 0x2DE | varies |  |  |  |
| 0x86 | 0x2DD | 5 |  |  |  |
| 0x87 | 0x2DC | 0 |  |  |  |
| 0x88 | 0x2D3 | 0 | yes |  |  |
| 0x89 | 0x2D2 | 0 |  |  |  |
| 0x8A | 0x2D1 | 0 | yes | `ServerTime` | **Receives** |
| 0x8B | 0x2D0 | 0 |  |  |  |
| 0x8C | 0x2D7 | 0 | yes |  |  |
| 0x8D | 0x2D6 | 8 |  |  |  |
| 0x8E | 0x2D5 | 8 |  |  |  |
| 0x8F | 0x2D4 | 8 |  |  |  |
| 0x90 | 0x2CB | 8 |  |  |  |
| 0x91 | 0x2CA | 1 |  |  |  |
| 0x92 | 0x2C9 | 1 |  |  |  |
| 0x93 | 0x2C8 | 5 |  |  |  |
| 0x95 | 0x2CE | 16 |  |  |  |
| 0x96 | 0x2CD | 4 |  |  |  |
| 0x97 | 0x2CC | 0 |  |  |  |
| 0x98 | 0x2C3 | 0 |  |  |  |
| 0x99 | 0x2C2 | 24 |  |  |  |
| 0x9A | 0x2C1 | 4 | yes |  |  |
| 0x9B | 0x2C0 | 2 |  |  |  |
| 0x9C | 0x2C7 | 0 |  |  |  |
| 0x9D | 0x2C6 | 5 |  |  |  |
| 0x9E | 0x2C5 | 0 |  |  |  |
| 0x9F | 0x2C4 | 0 |  |  |  |
| 0xA0 | 0x2FB | 4 |  |  |  |
| 0xA1 | 0x2FA | 0 | yes |  |  |
| 0xA2 | 0x2F9 | 0 | yes |  |  |
| 0xA3 | 0x2F8 | 8 |  |  |  |
| 0xA4 | 0x2FF | 1 |  |  |  |
| 0xA5 | 0x2FE | varies | yes |  |  |
| 0xA6 | 0x2FD | 6 | yes |  |  |
| 0xA7 | 0x2FC | 4 |  |  |  |
| 0xA8 | 0x2F3 | 0 |  |  |  |
| 0xA9 | 0x2F2 | 4 |  |  |  |
| 0xAA | 0x2F1 | 7 |  |  |  |
| 0xAB | 0x2F0 | 3 |  |  |  |
| 0xAC | 0x2F7 | 0 |  |  |  |
| 0xAD | 0x2F6 | 0 |  |  |  |
| 0xAE | 0x2F5 | varies |  |  |  |
| 0xAF | 0x2F4 | 12 | yes |  |  |
| 0xB0 | 0x2EB | 4 |  |  |  |
| 0xB1 | 0x2EA | 5 |  |  |  |
| 0xB2 | 0x2E9 | varies | yes |  |  |
| 0xB3 | 0x2E8 | 1 |  |  |  |
| 0xB4 | 0x2EF | varies |  |  |  |
| 0xB5 | 0x2EE | varies |  |  |  |
| 0xB6 | 0x2ED | 4 |  |  |  |
| 0xB7 | 0x2EC | 0 |  |  |  |
| 0xB8 | 0x2E3 | varies |  |  |  |
| 0xB9 | 0x2E2 | varies |  |  |  |
| 0xBA | 0x2E1 | 0 |  |  |  |
| 0xBB | 0x2E0 | 4 | yes |  |  |
| 0xBC | 0x2E7 | varies |  |  |  |
| 0xBD | 0x2E6 | 5 |  |  |  |
| 0xBE | 0x2E5 | 4 |  |  |  |
| 0xBF | 0x2E4 | 4 |  |  |  |
| 0xC0 | 0x29B | varies |  |  |  |
| 0xC1 | 0x29A | 1 |  |  |  |
| 0xC2 | 0x299 | 1 |  |  |  |
| 0xC3 | 0x298 | varies |  |  |  |
| 0xC4 | 0x29F | 12 |  |  |  |
| 0xC5 | 0x29E | varies |  |  |  |
| 0xC6 | 0x29D | varies |  |  |  |
| 0xC7 | 0x29C | 12 |  |  |  |
| 0xC8 | 0x293 | 1 |  |  |  |
| 0xC9 | 0x292 | varies |  |  |  |
| 0xCA | 0x291 | varies | yes |  |  |
| 0xCB | 0x290 | 4 |  |  |  |
| 0xCC | 0x297 | 0 |  |  |  |
| 0xCD | 0x296 | 12 |  |  |  |
| 0xCE | 0x295 | 8 |  |  |  |
| 0xCF | 0x294 | 8 |  |  |  |
| 0xD0 | 0x28B | 8 |  |  |  |
| 0xD1 | 0x28A | varies |  |  |  |
| 0xD2 | 0x289 | varies |  |  |  |
| 0xD3 | 0x288 | varies |  |  |  |
| 0xD4 | 0x28F | varies |  |  |  |
| 0xD5 | 0x28E | 0 |  |  |  |
| 0xD6 | 0x28D | 0 |  |  |  |
| 0xD7 | 0x28C | 0 |  |  |  |
| 0xD8 | 0x283 | 0 |  |  |  |
| 0xD9 | 0x282 | varies |  |  |  |
| 0xDA | 0x281 | 24 |  |  |  |
| 0xDB | 0x280 | 0 |  |  |  |
| 0xDC | 0x287 | 8 |  |  |  |
| 0xDD | 0x286 | 1 |  |  |  |
| 0xDE | 0x285 | varies |  |  |  |
| 0xDF | 0x284 | varies |  |  |  |
| 0xE0 | 0x2BB | 8 |  |  |  |
| 0xE1 | 0x2BA | varies |  |  |  |
| 0xE2 | 0x2B9 | varies |  |  |  |
| 0xE3 | 0x2B8 | varies |  |  |  |
| 0xE4 | 0x2BF | 4 |  |  |  |
| 0xE5 | 0x2BE | 4 |  |  |  |
| 0xE6 | 0x2BD | 8 | yes |  |  |
| 0xE7 | 0x2BC | 12 |  |  |  |
| 0xE8 | 0x2B3 | 8 |  |  |  |
| 0xE9 | 0x2B2 | varies |  |  |  |
| 0xEA | 0x2B1 | 5 |  |  |  |
| 0xEB | 0x2B0 | 4 |  |  |  |
| 0xEC | 0x2B7 | 5 |  |  |  |
| 0xED | 0x2B6 | 8 |  |  |  |
| 0xEE | 0x2B5 | 12 |  |  |  |
| 0xEF | 0x2B4 | 17 |  |  |  |
| 0xF0 | 0x2AB | 8 | yes |  |  |
| 0xF1 | 0x2AA | varies |  |  |  |
| 0xF2 | 0x2A9 | varies | yes |  |  |
| 0xF3 | 0x2A8 | 8 |  |  |  |
| 0xF4 | 0x2AF | 0 |  |  |  |
| 0xF5 | 0x2AE | 12 |  |  |  |
| 0xF6 | 0x2AD | 4 |  |  |  |
| 0xF7 | 0x2AC | 8 |  |  |  |
| 0xF8 | 0x2A3 | 12 |  |  |  |
| 0xF9 | 0x2A2 | varies |  |  |  |
| 0xFA | 0x2A1 | 12 | yes |  |  |
| 0xFB | 0x2A0 | 4 |  |  |  |
| 0xFC | 0x2A7 | 4 |  |  |  |
| 0xFF | 0x2A4 | 4 |  |  |  |
| 0x100 | 0x35B | 4 |  |  |  |
| 0x101 | 0x35A | 4 |  |  |  |
| 0x102 | 0x359 | 4 |  |  |  |
| 0x103 | 0x358 | 24 |  |  |  |
| 0x104 | 0x35F | 12 |  |  |  |
| 0x105 | 0x35E | 4 |  |  |  |
| 0x106 | 0x35D | 8 |  |  |  |
| 0x107 | 0x35C | 12 |  |  |  |
| 0x108 | 0x353 | 0 |  |  |  |
| 0x109 | 0x352 | 2 |  |  |  |
| 0x10A | 0x351 | 2 |  |  |  |
| 0x10B | 0x350 | 3 |  |  |  |
| 0x10C | 0x357 | varies |  |  |  |
| 0x10D | 0x356 | 8 |  |  |  |
| 0x10E | 0x355 | 16 |  |  |  |
| 0x10F | 0x354 | 0 |  |  |  |
| 0x111 | 0x34A | varies |  |  |  |
| 0x112 | 0x349 | 0 |  |  |  |
| 0x113 | 0x348 | 0 |  |  |  |
| 0x114 | 0x34F | 12 |  |  |  |
| 0x115 | 0x34E | 16 |  |  |  |
| 0x116 | 0x34D | 4 |  |  |  |
| 0x117 | 0x34C | 4 |  |  |  |
| 0x118 | 0x343 | 4 |  |  |  |
| 0x119 | 0x342 | 8 |  |  |  |
| 0x11A | 0x341 | 4 |  |  |  |
| 0x11B | 0x340 | 4 |  |  |  |
| 0x11C | 0x347 | 4 |  |  |  |
| 0x11D | 0x346 | 12 |  |  |  |
| 0x11E | 0x345 | 4 |  |  |  |
| 0x120 | 0x37B | 5 |  |  |  |
| 0x121 | 0x37A | 5 |  |  |  |
| 0x122 | 0x379 | 0 |  |  |  |
| 0x123 | 0x378 | 8 |  |  |  |
| 0x124 | 0x37F | 4 |  |  |  |
| 0x125 | 0x37E | 4 |  |  |  |
| 0x126 | 0x37D | 8 |  |  |  |
| 0x127 | 0x37C | 4 |  |  |  |
| 0x128 | 0x373 | 0 | yes |  |  |
| 0x129 | 0x372 | 4 |  |  |  |
| 0x12A | 0x371 | 8 |  |  |  |
| 0x12B | 0x370 | varies |  |  |  |
| 0x12D | 0x376 | 6 |  |  |  |
| 0x12E | 0x375 | 20 |  |  |  |
| 0x12F | 0x374 | 12 |  |  |  |
| 0x130 | 0x36B | 8 |  |  |  |
| 0x131 | 0x36A | 8 |  |  |  |
| 0x132 | 0x369 | 16 |  |  |  |
| 0x133 | 0x368 | 8 |  |  |  |
| 0x134 | 0x36F | 9 |  |  |  |
| 0x135 | 0x36E | 0 |  |  |  |
| 0x137 | 0x36C | 4 |  |  |  |
| 0x138 | 0x363 | 0 |  |  |  |
| 0x13A | 0x361 | 0 |  |  |  |
| 0x13B | 0x360 | 2 |  |  |  |
| 0x13C | 0x367 | 0 |  |  |  |
| 0x13D | 0x366 | 8 |  |  |  |
| 0x13E | 0x365 | 4 |  |  |  |
| 0x13F | 0x364 | 9 |  |  |  |
| 0x140 | 0x31B | varies |  |  |  |
| 0x141 | 0x31A | 4 | yes | `LearnSkill` | **Receives, not confirmed** |
| 0x142 | 0x319 | 0 | yes | `AllDataReceived` | **Receives** |
| 0x143 | 0x318 | 8 |  |  |  |
| 0x144 | 0x31F | 5 |  |  |  |
| 0x2711 | 0x254A | 4 |  |  |  |
| 0x2712 | 0x2549 | 4 |  |  |  |
| 0x2714 | 0x254F | 0 |  |  |  |
| 0x2715 | 0x254E | 0 |  |  |  |
| 0x2716 | 0x254D | 4 |  |  |  |
| 0x2717 | 0x254C | 5 |  |  |  |
| 0x2718 | 0x2543 | varies |  |  |  |
| 0x2721 | 0x257A | 4 |  |  |  |
| 0x2722 | 0x2579 | 8 |  |  |  |
| 0x2723 | 0x2578 | 14 |  |  |  |
| 0x2724 | 0x257F | 5 |  |  |  |
| 0x2725 | 0x257E | 4 |  |  |  |
| 0x2726 | 0x257D | 4 |  |  |  |
| 0x2727 | 0x257C | 8 |  |  |  |
| 0x2728 | 0x2573 | 4 |  |  |  |
| 0x2729 | 0x2572 | 16 |  |  |  |
| 0x272B | 0x2570 | 12 |  |  |  |

### NPC services

Message 0x25 asks an NPC for a service. The service number comes first in its
data. Only 1, 2, 4, 5, 6, 7 and 9 are implemented. At least these 109 exist, and a few more may be
missing:

0x01, 0x02, 0x03, 0x05, 0x06, 0x07, 0x08, 0x09, 0x0A, 0x0B, 0x0C, 0x0D, 0x0F, 0x11, 0x13, 0x15, 0x16, 0x17, 0x18, 0x1B, 0x1C, 0x1D, 0x1F, 0x21, 0x23, 0x24, 0x25, 0x26, 0x27, 0x28, 0x29, 0x2A, 0x2C, 0x2D, 0x2E, 0x2F, 0x30, 0x31, 0x32, 0x33, 0x34, 0x35, 0x36, 0x37, 0x38, 0x39, 0x3A, 0x3D, 0x3E, 0x3F, 0x42, 0x43, 0x45, 0x46, 0x47, 0x48, 0x49, 0x4A, 0x4B, 0x4D, 0x50, 0x51, 0x52, 0x54, 0x58, 0x59, 0x5A, 0x5C, 0x5D, 0x5E, 0x5F, 0x60, 0x61, 0x62, 0x63, 0x65, 0x66, 0x67, 0x68, 0x69, 0x6A, 0x6E, 0x70, 0x71, 0x72, 0x73, 0x76, 0x77, 0x78, 0x79, 0x7A, 0x7B, 0x7C, 0x7D, 0x7E, 0x7F, 0x80, 0x81, 0x82, 0x83, 0x84, 0x85, 0x86, 0x89, 0x8A, 0x8B, 0x8C, 0x8D, 0x8F
