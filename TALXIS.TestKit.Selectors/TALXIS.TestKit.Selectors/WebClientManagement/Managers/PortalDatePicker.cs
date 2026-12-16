using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using OpenQA.Selenium;
using TALXIS.TestKit.Selectors.DTO.Locators;

namespace TALXIS.TestKit.Selectors.WebClientManagement
{
    /// <summary>
    /// Enters a date into the date picker of a TALXIS Portal field by choosing its year, month and day in the calendar.
    /// </summary>
    /// <remarks>
    /// The calendar shows a picker of months under its days, headed by the shown year. The header opens a picker of years,
    /// twelve at a time, paged by two buttons: earlier years first, later years second. The days of the neighbouring months
    /// that fill the grid carry a class of their own.
    /// </remarks>
    internal static class PortalDatePicker
    {
        private const string DateFormat = "yyyy-MM-dd";

        private const int MaxYearPageSteps = 50;

        private const int MaxMonthClicks = 3;

        private const int MaxPickAttempts = 3;

        private static readonly TimeSpan SettleTime = TimeSpan.FromSeconds(2);

        private static readonly TimeSpan CalendarTimeout = TimeSpan.FromSeconds(10);

        private static readonly TimeSpan PickerChangeTimeout = TimeSpan.FromSeconds(3);

        private static readonly TimeSpan MonthShownTimeout = TimeSpan.FromSeconds(3);

        internal static void Pick(IWebDriver driver, IWebElement cell, string value)
        {
            var date = ParseDate(value);
            for (var attempt = 1; ; attempt++)
            {
                var input = cell.FindElement(PortalFormElementsLocators.DateInput);
                input.Click();

                var calendar = WaitForCalendar(driver, value);
                ChooseYear(driver, calendar, date.Year);
                ChooseMonth(driver, calendar, date);
                ChooseDay(driver, input, calendar, date.Day, value);

                if (StaysFilled(input))
                    return;

                if (attempt == MaxPickAttempts)
                    throw new InvalidOperationException($"The date picker took {value} but lost it again {MaxPickAttempts} times.");
            }
        }

        // A form that computes other fields from the date can render the field again and empty it a moment after the date was taken.
        private static bool StaysFilled(IWebElement input)
        {
            var until = DateTime.UtcNow + SettleTime;
            while (DateTime.UtcNow < until)
            {
                try
                {
                    if (string.IsNullOrEmpty(input.GetAttribute("value")))
                        return false;
                }
                catch (StaleElementReferenceException)
                {
                    return false;
                }

                Thread.Sleep(200);
            }

            return true;
        }

        private static DateTime ParseDate(string value)
        {
            if (!DateTime.TryParseExact(value, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                throw new ArgumentException($"The date '{value}' is not in the format {DateFormat}.", nameof(value));

            return date;
        }

        private static IWebElement WaitForCalendar(IWebDriver driver, string value)
        {
            return PortalPageManager.WaitUntil(
                driver,
                d => d.FindElements(PortalFormElementsLocators.Calendar).FirstOrDefault(calendar => calendar.Displayed),
                CalendarTimeout,
                $"The date picker showed no calendar to choose {value} in.");
        }

        private static void ChooseYear(IWebDriver driver, IWebElement calendar, int year)
        {
            var header = calendar.FindElement(PortalFormElementsLocators.CalendarPickerHeader);
            if (header.Text.Trim() == FormatNumber(year))
                return;

            header.Click();
            for (var step = 0; step <= MaxYearPageSteps; step++)
            {
                var years = WaitForYearButtons(driver, calendar);
                var target = years.FirstOrDefault(button => ReadYear(button) == year);
                if (target != null)
                {
                    target.Click();
                    WaitForYearHeader(driver, calendar, year);
                    return;
                }

                PageYears(driver, calendar, ReadYear(years[0]), year);
            }

            throw new NoSuchElementException($"The year picker of the date picker did not reach {year}.");
        }

        private static List<IWebElement> WaitForYearButtons(IWebDriver driver, IWebElement calendar)
        {
            return PortalPageManager.WaitUntil(
                driver,
                _ => FindPickerItems(calendar) is { Count: > 0 } items && items.All(item => ReadYear(item) != null) ? items : null,
                CalendarTimeout,
                "The date picker showed no years to choose from.");
        }

        private static void PageYears(IWebDriver driver, IWebElement calendar, int? firstShownYear, int year)
        {
            var earlier = year < firstShownYear;
            calendar.FindElements(PortalFormElementsLocators.CalendarPickerNavigation)[earlier ? 0 : 1].Click();
            PortalPageManager.WaitFor(driver, () => ReadYear(FindPickerItems(calendar).First()) is { } first && first != firstShownYear, PickerChangeTimeout);
        }

        private static void WaitForYearHeader(IWebDriver driver, IWebElement calendar, int year)
        {
            PortalPageManager.WaitUntil(
                driver,
                _ => calendar.FindElement(PortalFormElementsLocators.CalendarPickerHeader).Text.Trim() == FormatNumber(year) ? calendar : null,
                CalendarTimeout,
                $"The date picker did not show the year {year}.");
        }

        private static void ChooseMonth(IWebDriver driver, IWebElement calendar, DateTime date)
        {
            for (var attempt = 0; attempt < MaxMonthClicks; attempt++)
            {
                if (ClickMonthAndWaitForIt(driver, calendar, date))
                    return;
            }

            throw new NoSuchElementException($"The date picker did not show the month {date.Month} of {date.Year}.");
        }

        // A click on a month button does nothing while the calendar settles; clicking the chosen month again changes nothing.
        private static bool ClickMonthAndWaitForIt(IWebDriver driver, IWebElement calendar, DateTime date)
        {
            var monthIndex = date.Month - 1;
            FindPickerItems(calendar)[monthIndex].Click();
            return PortalPageManager.WaitFor(driver, () => ShowsMonth(calendar, monthIndex, DateTime.DaysInMonth(date.Year, date.Month)), MonthShownTimeout);
        }

        private static bool ShowsMonth(IWebElement calendar, int monthIndex, int dayCount)
        {
            return FindPickerItems(calendar)[monthIndex].GetAttribute("aria-selected") == "true"
                && calendar.FindElements(PortalFormElementsLocators.CalendarDaysOfShownMonth).Count == dayCount;
        }

        private static void ChooseDay(IWebDriver driver, IWebElement input, IWebElement calendar, int day, string value)
        {
            var target = PortalPageManager.WaitUntil(
                driver,
                _ => calendar.FindElements(PortalFormElementsLocators.CalendarDaysOfShownMonth).FirstOrDefault(button => button.Text.Trim() == FormatNumber(day)),
                CalendarTimeout,
                $"The calendar of the date picker shows no day {day} to choose {value}.");

            target.Click();
            PortalPageManager.WaitUntil(
                driver,
                d => HasTaken(d, input, calendar, day) ? input : null,
                CalendarTimeout,
                $"The date picker did not take {value}.");
        }

        // A date-only picker closes its calendar once a day is chosen; a picker that also offers a time keeps it open.
        private static bool HasTaken(IWebDriver driver, IWebElement input, IWebElement calendar, int day)
        {
            return !string.IsNullOrEmpty(input.GetAttribute("value"))
                && (driver.FindElements(PortalFormElementsLocators.Calendar).Count == 0 || IsSelected(calendar, day));
        }

        private static bool IsSelected(IWebElement calendar, int day)
        {
            return calendar.FindElements(PortalFormElementsLocators.CalendarSelectedDay).Any(button => button.Text.Trim() == FormatNumber(day));
        }

        private static List<IWebElement> FindPickerItems(IWebElement calendar)
        {
            return calendar.FindElements(PortalFormElementsLocators.CalendarPickerItems).ToList();
        }

        private static int? ReadYear(IWebElement item)
        {
            return int.TryParse(item.Text, NumberStyles.None, CultureInfo.InvariantCulture, out var year) ? year : null;
        }

        private static string FormatNumber(int number)
        {
            return number.ToString(CultureInfo.InvariantCulture);
        }
    }
}
