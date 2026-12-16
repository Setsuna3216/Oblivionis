namespace Oblivionis.Api;

// SM-2 with Anki-style Hard/Easy. Grade: 1 = Again, 3 = Hard, 4 = Good, 5 = Easy.
public static class Srs
{
    public static string Today() => DateTime.Now.ToString("yyyy-MM-dd");

    public static int NextInterval(int reps, int interval, double ease, int grade)
    {
        if (grade < 3) return 0;
        int good = reps switch
        {
            0 => 1,
            1 => 6,
            _ => Math.Max(interval + 1, (int)Math.Round(interval * ease))
        };
        return grade switch
        {
            3 => reps == 0 ? 1 : Math.Max(interval + 1, (int)Math.Round(Math.Max(interval, 1) * 1.2)),
            5 => reps == 0 ? 4 : Math.Max(good + 1, (int)Math.Round(good * 1.3)),
            _ => good
        };
    }

    public static void Apply(CardState s, int grade, DateTime now)
    {
        s.Interval = NextInterval(s.Reps, s.Interval, s.Ease, grade);
        if (grade < 3)
        {
            s.Reps = 0;
            s.Lapses++;
            s.Wrong++;
            s.Mistake = true;
        }
        else
        {
            s.Reps++;
            s.Correct++;
            if (grade > 3) s.Mistake = false; // Hard keeps it in the mistakes list
        }

        s.Ease = Math.Max(1.3, s.Ease + 0.1 - (5 - grade) * (0.08 + (5 - grade) * 0.02));
        s.Due = now.Date.AddDays(s.Interval).ToString("yyyy-MM-dd");
        s.UpdatedAt = now;
    }
}
