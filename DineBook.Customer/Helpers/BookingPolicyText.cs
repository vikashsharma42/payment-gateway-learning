using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using DineBook.Domain.Helpers;

namespace DineBook.Web.Admin.Helpers
{
    // Reads the text areas of the booking settings (table sizes and deposit rules). Shared by admin and manager forms.
    public static class BookingPolicyText
    {
        // One "seats: minimum" pair per line, for example "2: 400". Blank lines are skipped. Text that does not fit is refused here.
        [SuppressMessage("Performance", "CA1859:Use concrete types when possible for improved performance",
            Justification = "IReadOnlyList is the intended return type (API design choice). Do not change it to a concrete type.")]
        public static IReadOnlyList<TableSizeOption> ParseTableSizes(string text)
        {
            var lines = (text ?? string.Empty).Split('\n');
            var sizes = new List<TableSizeOption>();

            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i].Trim();
                if (line.Length == 0)
                    continue;

                var parts = line.Split(':');
                if (parts.Length != 2
                    || !int.TryParse(parts[0].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var seats)
                    || !decimal.TryParse(parts[1].Trim(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var minimum))
                {
                    throw new DomainException($"Table size line {i + 1} (\"{line}\") must read \"seats: minimum food order\", for example \"2: 400\".");
                }

                sizes.Add(new TableSizeOption(seats, minimum));
            }

            return sizes.AsReadOnly();
        }

        // One deposit rule per line: "kind, fewest guests, most guests, base amount, advance %, cancellation %".
        // For example "Standard, 1, 10, 1500, 40, 20". Blank lines are skipped. Text that does not fit is refused here.
        [SuppressMessage("Performance", "CA1859:Use concrete types when possible for improved performance",
            Justification = "IReadOnlyList is the intended return type (API design choice). Do not change it to a concrete type.")]
        public static IReadOnlyList<DepositRuleOption> ParseDepositRules(string text)
        {
            var lines = (text ?? string.Empty).Split('\n');
            var rules = new List<DepositRuleOption>();

            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i].Trim();
                if (line.Length == 0)
                    continue;

                var parts = line.Split(',').Select(p => p.Trim()).ToArray();
                if (parts.Length != 6
                    || !Enum.TryParse<ReservationKind>(parts[0], true, out var kind)
                    || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var fromGuests)
                    || !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var toGuests)
                    || !decimal.TryParse(parts[3], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var baseAmount)
                    || !decimal.TryParse(parts[4], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var advancePercent)
                    || !decimal.TryParse(parts[5], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var cancellationPercent))
                {
                    throw new DomainException($"Deposit line {i + 1} (\"{line}\") must read \"kind, fewest guests, most guests, base amount, advance %, cancellation %\", for example \"Standard, 1, 10, 1500, 40, 20\".");
                }

                rules.Add(new DepositRuleOption(kind, fromGuests, toGuests, baseAmount, advancePercent, cancellationPercent));
            }

            return rules.AsReadOnly();
        }

        // One table per line: "label, seats" or "label, seats, private". For example "T1, 2" or "PR1, 12, private".
        public static IReadOnlyList<NewTableRequest> ParseTables(string text)
        {
            var lines = (text ?? string.Empty).Split('\n');
            var tables = new List<NewTableRequest>();

            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i].Trim();
                if (line.Length == 0)
                    continue;

                var parts = line.Split(',').Select(p => p.Trim()).ToArray();
                var isPrivate = parts.Length == 3 && string.Equals(parts[2], "private", StringComparison.OrdinalIgnoreCase);
                var standard = parts.Length == 3 && string.Equals(parts[2], "no", StringComparison.OrdinalIgnoreCase);

                if (parts.Length < 2 || parts.Length > 3 || parts[0].Length == 0
                    || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var seats)
                    || (parts.Length == 3 && !isPrivate && !standard))
                {
                    throw new DomainException($"Table line {i + 1} (\"{line}\") must read \"label, seats\" or \"label, seats, private\", for example \"T1, 2\".");
                }

                tables.Add(new NewTableRequest(parts[0], seats, isPrivate));
            }

            return tables.AsReadOnly();
        }

        // One dish per line: "category | dish | price | description". The description is optional. An empty category means "Other".
        public static IReadOnlyList<NewMenuDishRequest> ParseMenu(string text)
        {
            var lines = (text ?? string.Empty).Split('\n');
            var dishes = new List<NewMenuDishRequest>();

            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i].Trim();
                if (line.Length == 0)
                    continue;

                var parts = line.Split('|').Select(p => p.Trim()).ToArray();
                if (parts.Length < 3 || parts.Length > 4 || parts[1].Length == 0
                    || !decimal.TryParse(parts[2], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var price))
                {
                    throw new DomainException($"Menu line {i + 1} (\"{line}\") must read \"category | dish | price | description\", for example \"Starters | Paneer tikka | 280 | Char-grilled\".");
                }

                dishes.Add(new NewMenuDishRequest(parts[0], parts[1], price, parts.Length == 4 ? parts[3] : string.Empty));
            }

            return dishes.AsReadOnly();
        }
    }
}
