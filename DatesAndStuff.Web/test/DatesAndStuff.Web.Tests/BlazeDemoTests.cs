using System;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using FluentAssertions;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using SeleniumExtras.WaitHelpers;
using OpenQA.Selenium.Support.UI;

namespace DatesAndStuff.Web.Tests;

[TestFixture]
public class BlazeDemoTests
{
    private IWebDriver driver;
    private const string BaseURL = "https://blazedemo.com";
    private string desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);

    private const double maxPrice = 300.0;

    [SetUp]
    public void SetupTest()
    {
        driver = new ChromeDriver();
    }

    [TearDown]
    public void TeardownTest()
    {
        try
        {
            driver.Quit();
            driver.Dispose();
        }
        catch (Exception)
        {
            // 
        }
    }

    [Test]
    public void FlightSearch_MexicoCityToDublin_ShouldHaveAtLeastThreeFlights()
    {
        driver.Navigate().GoToUrl(BaseURL);


        var dropDown = new SelectElement(driver.FindElement(By.Name("fromPort")));
        dropDown.SelectByValue("Mexico City");

        var dropDownDest = new SelectElement(driver.FindElement(By.Name("toPort")));
        dropDownDest.SelectByValue("Dublin");

        var submitButton = driver.FindElement(By.CssSelector("input[type='submit']"));
        submitButton.Click();


        var rows = driver.FindElements(By.CssSelector("table.table tbody tr"));
        rows.Count.Should().BeGreaterThanOrEqualTo(3);

        foreach (var row in rows)
        {
            var price = double.Parse(row.FindElement(By.XPath("td[6]")).Text.Replace("$", ""), System.Globalization.CultureInfo.InvariantCulture);

            if(price < maxPrice)
            {
                var screenShot = ((ITakesScreenshot)driver).GetScreenshot();
                screenShot.SaveAsFile(Path.Combine(desktopPath, $"cheap_flight_to_Dublin_{price}.png"));
            }
        }
    }
}