#import <UIKit/UIKit.h>

// All generator access and sequence changes are serialized on the main queue.
static NSUInteger sequence = 0;
static UIImpactFeedbackGenerator *light, *medium, *firm;

static UIImpactFeedbackGenerator *Generator(int level)
{
    static dispatch_once_t once;
    dispatch_once(&once, ^{
        light = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleLight];
        medium = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleMedium];
        firm = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleHeavy];
    });
    return level < 110 ? light : level < 170 ? medium : firm;
}

static void Pulse(NSUInteger ticket, int level, int delayMs)
{
    if (level <= 0) return;
    UIImpactFeedbackGenerator *generator = Generator(level);
    void (^play)(void) = ^{
        if (ticket == sequence && UIApplication.sharedApplication.applicationState == UIApplicationStateActive)
            [generator impactOccurredWithIntensity:level / 255.0];
    };
    if (delayMs == 0) play();
    else {
        [generator prepare];
        dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)delayMs * NSEC_PER_MSEC),
                       dispatch_get_main_queue(), play);
    }
}

extern "C" void CelestialImpact(int first, int second, int third, int spacing)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        NSUInteger ticket = ++sequence;
        Pulse(ticket, first, 0);
        Pulse(ticket, second, spacing);
        Pulse(ticket, third, spacing * 2);
    });
}

extern "C" void CelestialStopImpacts(void)
{
    dispatch_async(dispatch_get_main_queue(), ^{ ++sequence; });
}
