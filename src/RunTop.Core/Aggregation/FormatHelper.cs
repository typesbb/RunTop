using System.Text;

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

    public static string NormalizeSymbolName(string value)
    {
        if (string.IsNullOrEmpty(value) || !value.Contains('`'))
        {
            return value;
        }

        var builder = new StringBuilder(value.Length + 8);
        for (var i = 0; i < value.Length; i++)
        {
            if (value[i] != '`' || i + 1 >= value.Length || !char.IsDigit(value[i + 1]))
            {
                builder.Append(value[i]);
                continue;
            }

            var arityEnd = i + 1;
            while (arityEnd < value.Length && char.IsDigit(value[arityEnd]))
            {
                arityEnd++;
            }

            if (arityEnd < value.Length && value[arityEnd] == '[')
            {
                var depth = 0;
                var end = arityEnd;
                for (; end < value.Length; end++)
                {
                    if (value[end] == '[')
                    {
                        depth++;
                    }
                    else if (value[end] == ']')
                    {
                        depth--;
                        if (depth == 0)
                        {
                            break;
                        }
                    }
                }

                if (end < value.Length)
                {
                    builder.Append('<');
                    builder.Append(NormalizeSymbolName(value[(arityEnd + 1)..end]));
                    builder.Append('>');
                    i = end;
                    continue;
                }
            }

            var arity = int.Parse(value.AsSpan(i + 1, arityEnd - i - 1));
            builder.Append('<');
            for (var comma = 1; comma < arity; comma++)
            {
                builder.Append(',');
            }

            builder.Append('>');
            i = arityEnd - 1;
        }

        return builder.ToString();
    }
}
