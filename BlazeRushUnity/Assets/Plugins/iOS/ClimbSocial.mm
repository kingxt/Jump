#import <UIKit/UIKit.h>
#import <GameKit/GameKit.h>
#import <LinkPresentation/LinkPresentation.h>
#include <stdio.h>
extern "C" UIViewController *UnityGetGLViewController(void);
extern "C" void UnitySendMessage(const char *, const char *, const char *);

extern "C" const char *BlazePreferredLanguage() {
    return NSBundle.mainBundle.preferredLocalizations.firstObject.UTF8String;
}

// Give the share sheet a branded preview while still sending a real image.
@interface BlazeScoreItem : NSObject <UIActivityItemSource>
@property(nonatomic,strong) UIImage *card;
@property(nonatomic,copy) NSString *title;
@end

@implementation BlazeScoreItem
- (id)activityViewControllerPlaceholderItem:(UIActivityViewController *)controller {
    return self.card;
}
- (id)activityViewController:(UIActivityViewController *)controller itemForActivityType:(UIActivityType)activity {
    return self.card;
}
- (NSString *)activityViewController:(UIActivityViewController *)controller subjectForActivityType:(UIActivityType)activity {
    return self.title;
}
- (LPLinkMetadata *)activityViewControllerLinkMetadata:(UIActivityViewController *)controller {
    LPLinkMetadata *metadata = [LPLinkMetadata new];
    metadata.title = self.title;
    metadata.imageProvider = [[NSItemProvider alloc] initWithObject:self.card];
    NSDictionary *icons = [NSBundle.mainBundle objectForInfoDictionaryKey:@"CFBundleIcons"];
    NSString *name = [icons[@"CFBundlePrimaryIcon"][@"CFBundleIconFiles"] lastObject];
    UIImage *icon = name ? [UIImage imageNamed:name] : nil;
    if (icon) metadata.iconProvider = [[NSItemProvider alloc] initWithObject:icon];
    return metadata;
}
@end

extern "C" void BlazeShare(const char *message, const char *title, const char *imagePath) {
    NSString *text = [NSString stringWithUTF8String:message];
    NSString *subject = [NSString stringWithUTF8String:title];
    NSString *path = imagePath ? [NSString stringWithUTF8String:imagePath] : nil;
    dispatch_async(dispatch_get_main_queue(), ^{
        UIViewController *root = UnityGetGLViewController();
        UIImage *card = path ? [UIImage imageWithContentsOfFile:path] : nil;
        NSMutableArray *items = [NSMutableArray array];
        if (card) {
            BlazeScoreItem *item = [BlazeScoreItem new];
            item.card = card;
            item.title = subject;
            [items addObject:item];
        }
        [items addObject:text];
        UIActivityViewController *sheet = [[UIActivityViewController alloc]
            initWithActivityItems:items applicationActivities:nil];
        sheet.popoverPresentationController.sourceView = root.view;
        sheet.popoverPresentationController.sourceRect = CGRectMake(CGRectGetMidX(root.view.bounds),
            CGRectGetMidY(root.view.bounds), 1, 1);
        [root presentViewController:sheet animated:YES completion:nil];
    });
}

// GameKit can call the handler again after sign-out or an account change.
// Defer interactive authentication until the player taps Connect.
static UIViewController *signInController;

static void GameCenterLog(NSString *message) {
    fprintf(stderr, "[BlazeRush] Game Center %s\n", message.UTF8String);
}

static NSString *PlayerID() {
    GKLocalPlayer *player = GKLocalPlayer.localPlayer;
    return player.isAuthenticated ? player.gamePlayerID : @"";
}

static void NotifyPlayer(NSString *host) {
    NSString *player = PlayerID();
    GameCenterLog(player.length ? @"authenticated" :
          signInController ? @"requires sign-in" : @"unavailable");
    UnitySendMessage(host.UTF8String, "ReceivePlayer", player.UTF8String);
}

static void PresentSignIn(NSString *host) {
    UIViewController *root = UnityGetGLViewController();
    if (!root.view.window || root.presentedViewController) {
        NotifyPlayer(host);
        return;
    }
    [root presentViewController:signInController animated:YES completion:nil];
    signInController = nil;
}

extern "C" void BlazeAuthenticate(const char *name, bool interactive) {
    NSString *host = [NSString stringWithUTF8String:name];
    dispatch_async(dispatch_get_main_queue(), ^{
        GKLocalPlayer *player = GKLocalPlayer.localPlayer;
        if (interactive && player.isAuthenticated) { NotifyPlayer(host); return; }
        if (interactive && signInController) { PresentSignIn(host); return; }
        __block BOOL showOnce = interactive;
        player.authenticateHandler = ^(UIViewController *controller, NSError *error) {
            dispatch_async(dispatch_get_main_queue(), ^{
                signInController = controller;
                BOOL present = controller && showOnce;
                showOnce = NO;
                if (present) { PresentSignIn(host); return; }
                if (error) GameCenterLog([NSString stringWithFormat:@"authentication: %@", error]);
                NotifyPlayer(host);
            });
        };
    });
}

static void Reply(NSString *host, int request, NSDictionary *payload) {
    NSMutableDictionary *result = [payload mutableCopy];
    result[@"request"] = @(request);
    NSData *bytes = [NSJSONSerialization dataWithJSONObject:result options:0 error:nil];
    NSString *json = [[NSString alloc] initWithData:bytes encoding:NSUTF8StringEncoding];
    dispatch_async(dispatch_get_main_queue(), ^{
        UnitySendMessage(host.UTF8String, "ReceiveScores", json.UTF8String);
    });
}

extern "C" void BlazeScores(const char *name, const char *playerID, const char *boardID,
                            int request, int week, int height, bool global) {
    NSString *host = [NSString stringWithUTF8String:name];
    NSString *owner = [NSString stringWithUTF8String:playerID];
    NSString *identifier = [NSString stringWithUTF8String:boardID];
    if (![owner isEqualToString:PlayerID()]) { NotifyPlayer(host); return; }
    void (^fail)(NSString *, NSError *) = ^(NSString *stage, NSError *error) {
        GameCenterLog([NSString stringWithFormat:@"%@ (%@, %d): %@", stage, identifier, week, error]);
        Reply(host, request, @{@"failed":@YES});
    };
    [GKLeaderboard loadLeaderboardsWithIDs:@[identifier] completionHandler:^(NSArray<GKLeaderboard *> *boards, NSError *error) {
        GKLeaderboard *board = boards.firstObject;
        NSDateFormatter *fmt = [NSDateFormatter new];
        fmt.locale = [NSLocale localeWithLocaleIdentifier:@"en_US_POSIX"];
        fmt.timeZone = [NSTimeZone timeZoneForSecondsFromGMT:0];
        fmt.dateFormat = @"yyyyMMdd";
        if (error || !board) { fail(@"load weekly leaderboard", error); return; }
        if (!board.startDate || board.startDate.timeIntervalSinceNow > 0 ||
            [fmt stringFromDate:board.startDate].intValue != week) {
            fail([NSString stringWithFormat:@"unexpected start date %@", board.startDate], nil);
            return;
        }
        if (![owner isEqualToString:PlayerID()]) { fail(@"player changed", nil); return; }
        void (^read)(NSError *) = ^(NSError *submissionError) {
            if (submissionError) { fail(@"submit score", submissionError); return; }
            if (height > 0) GameCenterLog([NSString stringWithFormat:@"submitted %@ score=%d", identifier, height]);
            [board loadEntriesForPlayerScope:global?GKLeaderboardPlayerScopeGlobal:GKLeaderboardPlayerScopeFriendsOnly
                timeScope:GKLeaderboardTimeScopeAllTime range:NSMakeRange(1,100)
                completionHandler:^(GKLeaderboardEntry *selfEntry, NSArray<GKLeaderboardEntry *> *entries, NSInteger count, NSError *loadError) {
                    if (loadError || ![owner isEqualToString:PlayerID()]) { fail(@"read entries", loadError); return; }
                    NSMutableArray *rows = [NSMutableArray array];
                    for (GKLeaderboardEntry *item in entries) {
                        [rows addObject:@{@"rank":@(item.rank),@"score":@(item.score),
                            @"alias":item.player.displayName ?: @"—",
                            @"me":@([item.player.gamePlayerID isEqual:owner])}];
                    }
                    GameCenterLog([NSString stringWithFormat:@"loaded %@ (%@) start=%@ entries=%lu score=%ld rank=%ld",
                        identifier, global ? @"global" : @"friends", board.startDate, (unsigned long)entries.count,
                        (long)selfEntry.score, (long)selfEntry.rank]);
                    Reply(host,request,@{@"week":@(week),@"global":@(global),@"confirmed":@(height),
                        @"score":@(selfEntry.score),@"rank":@(selfEntry.rank),@"entries":rows});
                }];
        };
        if (height>0) [board submitScore:height context:3 player:GKLocalPlayer.localPlayer completionHandler:read];
        else read(nil);
    }];
}
