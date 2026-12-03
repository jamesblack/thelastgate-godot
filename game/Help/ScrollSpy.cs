using System;
using System.Collections.Generic;

namespace TheLastGate.Help;

public static class ScrollSpy
{
    private const double Tolerance = 1;

    // The active heading is the last one above a reading line. The line sits at the top of the view until the last
    // screenful of scrolling, then slides down to the bottom edge, so headings too near the end to reach the top still
    // take their turn, and the same scroll position always gives the same heading.
    public static int ActiveHeading(
        IReadOnlyList<float> headingTops,
        double scrolled,
        double viewHeight,
        double contentHeight)
    {
        var scrollRange = contentHeight - viewHeight;
        var slideStart = Math.Max(scrollRange - viewHeight, 0);
        var slide = scrolled > slideStart && scrollRange > slideStart
            ? Math.Min((scrolled - slideStart) / (scrollRange - slideStart), 1)
            : 0;
        var readingLine = scrolled + viewHeight * slide + Tolerance;

        var active = 0;
        for (var heading = 0; heading < headingTops.Count; heading++)
        {
            if (headingTops[heading] <= readingLine)
            {
                active = heading;
            }
        }

        return active;
    }
}
