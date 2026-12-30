#import <Foundation/Foundation.h>
#import <UIKit/UIKit.h>
#import <CoreHaptics/CoreHaptics.h>

static CHHapticEngine *_blazeHapticEngine = nil;

// Serialize preparation and playback without blocking Unity's main thread.
static dispatch_queue_t BlazeHapticsQueue(void) {
    static dispatch_queue_t queue = dispatch_queue_create("com.jzzz.blazerush.haptics", DISPATCH_QUEUE_SERIAL);
    return queue;
}

static BOOL StartBlazeHapticEngine(void) {
    NSError *err = nil;
    if (_blazeHapticEngine == nil) {
        _blazeHapticEngine = [[CHHapticEngine alloc] initAndReturnError:&err];
        _blazeHapticEngine.playsHapticsOnly = YES;
        _blazeHapticEngine.autoShutdownEnabled = YES;
    }
    // Also restart after an idle timeout or an interruption.
    return [_blazeHapticEngine startAndReturnError:&err];
}

extern "C" {
    void _BlazePrepareHaptics(void) {
        dispatch_async(BlazeHapticsQueue(), ^{
            if ([CHHapticEngine.capabilitiesForHardware supportsHaptics])
                StartBlazeHapticEngine();
        });
    }

    void _BlazePlayHapticPreset(int presetId) {
        dispatch_async(BlazeHapticsQueue(), ^{
            if (![CHHapticEngine.capabilitiesForHardware supportsHaptics]) {
                dispatch_async(dispatch_get_main_queue(), ^{
                    UIImpactFeedbackGenerator *gen = [[UIImpactFeedbackGenerator alloc] initWithStyle:
                        (presetId == 0 ? UIImpactFeedbackStyleLight :
                         presetId == 5 ? UIImpactFeedbackStyleSoft :
                         presetId >= 2 ? UIImpactFeedbackStyleHeavy : UIImpactFeedbackStyleMedium)];
                    [gen impactOccurred];
                });
                return;
            }

            if (!StartBlazeHapticEngine()) return;

            NSMutableArray<CHHapticEvent *> *events = [NSMutableArray array];
            switch (presetId) {
                case 5: { // A short soft load before the sharper release.
                    CHHapticEventParameter *i = [[CHHapticEventParameter alloc] initWithParameterID:CHHapticEventParameterIDHapticIntensity value:0.36f];
                    CHHapticEventParameter *s = [[CHHapticEventParameter alloc] initWithParameterID:CHHapticEventParameterIDHapticSharpness value:0.12f];
                    [events addObject:[[CHHapticEvent alloc] initWithEventType:CHHapticEventTypeHapticContinuous parameters:@[i, s] relativeTime:0 duration:0.055]];
                    break;
                }
                case 0: { // CordTensionTick
                    CHHapticEventParameter *i = [[CHHapticEventParameter alloc] initWithParameterID:CHHapticEventParameterIDHapticIntensity value:0.38f];
                    CHHapticEventParameter *s = [[CHHapticEventParameter alloc] initWithParameterID:CHHapticEventParameterIDHapticSharpness value:0.85f];
                    [events addObject:[[CHHapticEvent alloc] initWithEventType:CHHapticEventTypeHapticTransient parameters:@[i, s] relativeTime:0.0]];
                    break;
                }
                case 1: { // GoodBounce
                    CHHapticEventParameter *i = [[CHHapticEventParameter alloc] initWithParameterID:CHHapticEventParameterIDHapticIntensity value:0.58f];
                    CHHapticEventParameter *s = [[CHHapticEventParameter alloc] initWithParameterID:CHHapticEventParameterIDHapticSharpness value:0.48f];
                    [events addObject:[[CHHapticEvent alloc] initWithEventType:CHHapticEventTypeHapticTransient parameters:@[i, s] relativeTime:0.0]];
                    break;
                }
                case 2: { // PerfectArmorSmash
                    CHHapticEventParameter *i1 = [[CHHapticEventParameter alloc] initWithParameterID:CHHapticEventParameterIDHapticIntensity value:1.0f];
                    CHHapticEventParameter *s1 = [[CHHapticEventParameter alloc] initWithParameterID:CHHapticEventParameterIDHapticSharpness value:0.95f];
                    [events addObject:[[CHHapticEvent alloc] initWithEventType:CHHapticEventTypeHapticTransient parameters:@[i1, s1] relativeTime:0.0]];
                    break;
                }
                case 3: { // JetWingRoar
                    CHHapticEventParameter *i = [[CHHapticEventParameter alloc] initWithParameterID:CHHapticEventParameterIDHapticIntensity value:0.70f];
                    CHHapticEventParameter *s = [[CHHapticEventParameter alloc] initWithParameterID:CHHapticEventParameterIDHapticSharpness value:0.45f];
                    [events addObject:[[CHHapticEvent alloc] initWithEventType:CHHapticEventTypeHapticContinuous parameters:@[i, s] relativeTime:0.0 duration:0.60]];
                    break;
                }
                case 4: { // GuardianHeartbeat (Lub-Dub)
                    CHHapticEventParameter *i1 = [[CHHapticEventParameter alloc] initWithParameterID:CHHapticEventParameterIDHapticIntensity value:0.85f];
                    CHHapticEventParameter *s1 = [[CHHapticEventParameter alloc] initWithParameterID:CHHapticEventParameterIDHapticSharpness value:0.20f];
                    CHHapticEventParameter *i2 = [[CHHapticEventParameter alloc] initWithParameterID:CHHapticEventParameterIDHapticIntensity value:0.55f];
                    CHHapticEventParameter *s2 = [[CHHapticEventParameter alloc] initWithParameterID:CHHapticEventParameterIDHapticSharpness value:0.15f];
                    [events addObject:[[CHHapticEvent alloc] initWithEventType:CHHapticEventTypeHapticTransient parameters:@[i1, s1] relativeTime:0.0]];
                    [events addObject:[[CHHapticEvent alloc] initWithEventType:CHHapticEventTypeHapticTransient parameters:@[i2, s2] relativeTime:0.12]];
                    break;
                }
            }

            NSError *err = nil;
            CHHapticPattern *pattern = [[CHHapticPattern alloc] initWithEvents:events parameters:@[] error:&err];
            if (pattern && !err) {
                id<CHHapticPatternPlayer> player = [_blazeHapticEngine createPlayerWithPattern:pattern error:&err];
                [player startAtTime:0 error:&err];
            }
        });
    }
}
