namespace RunTop.Core.Aggregation;

public static class FormatHelper
{
    public static string FormatBytes(long bytes)
    {
        if (bytes >= 1_073_741_824)
        {
            return $"{bytes / 1_073_741_824.0:0.0} GB";
        }

        if (bytes >= 1_048_576)
        {
            return $"{bytes / 1_048_576.0:0.0} MB";
        }

        if (bytes >= 1024)
        {
            return $"{bytes / 1024.0:0.0} KB";
        }

        return $"{bytes} B";
    }

    public static string FormatIoAmount(double amount, bool isRate)
    {
        if (isRate)
        {
            return $"{amount:0.0}/s";
        }

        if (amount >= 1_048_576)
        {
            return $"{amount / 1_048_576.0:0.0} MB";
        }

        if (amount >= 1024)
        {
            return $"{amount / 1024.0:0.0} KB";
        }

        return $"{amount:0} B";
    }
}
