#import <UIKit/UIKit.h>
#import <GameKit/GameKit.h>
extern "C" UIViewController *UnityGetGLViewController(void);
extern "C" void UnitySendMessage(const char *, const char *, const char *);

static NSString *pending;
extern "C" void BlazeOpenURL(NSURL *url) {
    if ([url.scheme.lowercaseString isEqualToString:@"blazerush"]) pending = [url.absoluteString copy];
}
extern "C" const char *BlazePollInvite() { return pending.UTF8String; }
extern "C" void BlazeConsumeInvite() { pending = nil; }

extern "C" void BlazeShare(const char *message) {
    NSString *text = [NSString stringWithUTF8String:message];
    dispatch_async(dispatch_get_main_queue(), ^{
        UIViewController *root = UnityGetGLViewController();
        UIActivityViewController *sheet = [[UIActivityViewController alloc]
            initWithActivityItems:@[text] applicationActivities:nil];
        sheet.popoverPresentationController.sourceView = root.view;
        sheet.popoverPresentationController.sourceRect = CGRectMake(CGRectGetMidX(root.view.bounds),
            CGRectGetMidY(root.view.bounds), 1, 1);
        [root presentViewController:sheet animated:YES completion:nil];
    });
}

static void Reply(NSString *host, NSDictionary *payload) {
    NSData *bytes = [NSJSONSerialization dataWithJSONObject:payload options:0 error:nil];
    NSString *json = [[NSString alloc] initWithData:bytes encoding:NSUTF8StringEncoding];
    dispatch_async(dispatch_get_main_queue(), ^{
        UnitySendMessage(host.UTF8String, "ReceiveScores", json.UTF8String);
    });
}

static void Fetch(NSString *host, int week, int height, bool global) {
    NSString *identifier = @"com.kingxt.blazerush.height.v9";
    [GKLeaderboard loadLeaderboardsWithIDs:@[identifier] completionHandler:^(NSArray<GKLeaderboard *> *boards, NSError *error) {
        GKLeaderboard *board = boards.firstObject;
        NSDateFormatter *fmt = [NSDateFormatter new];
        fmt.locale = [NSLocale localeWithLocaleIdentifier:@"en_US_POSIX"];
        fmt.timeZone = [NSTimeZone timeZoneForSecondsFromGMT:0];
        fmt.dateFormat = @"yyyyMMdd";
        if (error || !board.startDate || [fmt stringFromDate:board.startDate].intValue != week) {
            Reply(host,@{@"failed":@YES});
            return;
        }
        void (^read)(NSError *) = ^(NSError *submissionError) {
            if (submissionError) { Reply(host,@{@"failed":@YES}); return; }
            [board loadEntriesForPlayerScope:global?GKLeaderboardPlayerScopeGlobal:GKLeaderboardPlayerScopeFriendsOnly
                timeScope:GKLeaderboardTimeScopeAllTime range:NSMakeRange(1,100)
                completionHandler:^(GKLeaderboardEntry *selfEntry, NSArray<GKLeaderboardEntry *> *entries, NSInteger count, NSError *loadError) {
                    if (loadError) { Reply(host,@{@"failed":@YES}); return; }
                    NSMutableArray *rows = [NSMutableArray array];
                    NSInteger currentRank = -1, previous = -1;
                    for (GKLeaderboardEntry *item in entries) {
                        if (item.score != previous) currentRank = item.rank;
                        previous = item.score;
                        [rows addObject:@{@"rank":@(currentRank),@"score":@(item.score),
                            @"alias":item.player.displayName ?: @"—",
                            @"me":@([item.player.gamePlayerID isEqual:GKLocalPlayer.localPlayer.gamePlayerID])}];
                    }
                    Reply(host,@{@"week":@(week),@"global":@(global),@"confirmed":@(height),
                        @"score":@(selfEntry.score),@"rank":@(selfEntry.rank),@"entries":rows});
                }];
        };
        if (height>0) [board submitScore:height context:3 player:GKLocalPlayer.localPlayer completionHandler:read];
        else read(nil);
    }];
}

extern "C" void BlazeScores(const char *name, int week, int score, bool global, bool login) {
    NSString *host = [NSString stringWithUTF8String:name];
    dispatch_async(dispatch_get_main_queue(), ^{
        GKLocalPlayer *player = GKLocalPlayer.localPlayer;
        if (player.isAuthenticated) { Fetch(host,week,score,global); return; }
        if (!login) { Reply(host,@{@"failed":@YES}); return; }
        __block BOOL handled = NO;
        player.authenticateHandler = ^(UIViewController *controller, NSError *error) {
            if (handled) return;
            if (controller) {
                [UnityGetGLViewController() presentViewController:controller animated:YES completion:nil];
                return;
            }
            handled = YES;
            if (GKLocalPlayer.localPlayer.isAuthenticated) Fetch(host,week,score,global);
            else Reply(host,@{@"failed":@YES});
        };
    });
}
