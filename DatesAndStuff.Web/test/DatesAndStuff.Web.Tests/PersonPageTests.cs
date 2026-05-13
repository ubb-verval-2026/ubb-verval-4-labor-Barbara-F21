using System;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using FluentAssertions;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;
using SeleniumExtras.WaitHelpers;

namespace DatesAndStuff.Web.Tests;

[TestFixture]
public class PersonPageTests
{
    private IWebDriver driver;
    private StringBuilder verificationErrors;
    private const string BaseURL = "http://localhost:5091";
    private bool acceptNextAlert = true;

    private Process? _blazorProcess;

    [OneTimeSetUp]
    public void StartBlazorServer()
    {
        var webProjectPath = Path.GetFullPath(Path.Combine(
            Assembly.GetExecutingAssembly().Location,
            "../../../../../../src/DatesAndStuff.Web/DatesAndStuff.Web.csproj"
            ));

        var webProjFolderPath = Path.GetDirectoryName(webProjectPath);

        var startInfo = new ProcessStartInfo
        {
            FileName = "dotnet",
            //Arguments = $"run --project \"{webProjectPath}\"",
            //Arguments = "dotnet run --no-build",
            Arguments = "run",
            WorkingDirectory = webProjFolderPath,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };

        _blazorProcess = Process.Start(startInfo);

        // Wait for the app to become available
        var client = new HttpClient();
        var timeout = TimeSpan.FromSeconds(30);
        var start = DateTime.Now;

        while (DateTime.Now - start < timeout)
        {
            try
            {
                var result = client.GetAsync(BaseURL).Result;
                if (result.IsSuccessStatusCode)
                {
                    break;
                }
            }
            catch (Exception e)
            {
                Thread.Sleep(1000);
            }
        }
    }

    [OneTimeTearDown]
    public void StopBlazorServer()
    {
        if (_blazorProcess != null && !_blazorProcess.HasExited)
        {
            _blazorProcess.Kill(true);
            _blazorProcess.Dispose();
        }
    }

    [SetUp]
    public void SetupTest()
    {
        driver = new ChromeDriver();
        verificationErrors = new StringBuilder();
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
            // Ignore errors if unable to close the browser
        }
        Assert.That(verificationErrors.ToString(), Is.EqualTo(""));
    }

    //[Test]
    [TestCase(5.0, 5250.0)]
    [TestCase(10.15, 5507.5)]
    [TestCase(0.0,5000.0)]
    [TestCase(-9.0,4550.0)]
    [TestCase(-1.1, 4945)]
    //[TestCase(-10.0, 4500.0)]
    public void Person_SalaryIncrease_ShouldIncrease(double percentage, double expectedSalaryValue)
    {
        // Arrange
        driver.Navigate().GoToUrl(BaseURL);
        driver.FindElement(By.XPath("//*[@data-test='PersonPageNavigation']")).Click();

        var wait = new WebDriverWait(driver, TimeSpan.FromSeconds(5));

        //nem megy a negativra hanem
        //megvarjuk hogy letezzen az elem
        wait.Until(ExpectedConditions.ElementExists(By.XPath("//*[@data-test='SalaryIncreasePercentageInput']")));
        Thread.Sleep(500);
        //Blazornak ido kell, mig renderelessel kesz lesz

        //var input = wait.Until(ExpectedConditions.ElementExists(By.XPath("//*[@data-test='SalaryIncreasePercentageInput']")));
        var input = driver.FindElement(By.XPath("//*[@data-test='SalaryIncreasePercentageInput']")); //ujra megkeresi s most mar stabil
        input.Clear();
        input.SendKeys(percentage.ToString(System.Globalization.CultureInfo.InvariantCulture)); //Windows -9,0 s Blazer -9.0

        // Act
        var submitButton = driver.FindElement(By.XPath("//*[@data-test='SalaryIncreaseSubmitButton']")); //ezt is ujra megkeresi s igy megy
        submitButton.Click();


        // Assert
        var salaryLabel = wait.Until(ExpectedConditions.ElementExists(By.XPath("//*[@data-test='DisplayedSalary']")));
        var salaryAfterSubmission = double.Parse(salaryLabel.Text);
        salaryAfterSubmission.Should().BeApproximately(expectedSalaryValue, 0.001);
    }

    [TestCase(-10.0)]
    [TestCase(-10.1)]
    [TestCase(-11.2)]
    [TestCase(-100.0)]
    [TestCase(-150.0)]
    public void Person_SalaryIncrease_ShouldThrowError(double percentage)
    {
        // Arrange
        driver.Navigate().GoToUrl(BaseURL);
        driver.FindElement(By.XPath("//*[@data-test='PersonPageNavigation']")).Click();

        var wait = new WebDriverWait(driver, TimeSpan.FromSeconds(5));

        //nem megy a negativra hanem
        //megvarjuk hogy letezzen az elem
        wait.Until(ExpectedConditions.ElementExists(By.XPath("//*[@data-test='SalaryIncreasePercentageInput']")));
        Thread.Sleep(500);
        //Blazornak ido kell, mig renderelessel kesz lesz

        //var input = wait.Until(ExpectedConditions.ElementExists(By.XPath("//*[@data-test='SalaryIncreasePercentageInput']")));
        var input = driver.FindElement(By.XPath("//*[@data-test='SalaryIncreasePercentageInput']")); //ujra megkeresi s most mar stabil
        input.Clear();
        input.SendKeys(percentage.ToString(System.Globalization.CultureInfo.InvariantCulture)); //Windows -9,0 s Blazer -9.0

        // Act
        var submitButton = driver.FindElement(By.XPath("//*[@data-test='SalaryIncreaseSubmitButton']")); //ezt is ujra megkeresi s igy megy
        submitButton.Click();

        // Assert
        Thread.Sleep(500);

        var validationSummary = driver.FindElement(By.XPath("//*[@data-test='ValidationSummary']"));
        validationSummary.Text.Should().NotBeEmpty();

        var validationMessage = driver.FindElement(By.XPath("//*[@data-test='ValidationMessage']"));
        validationMessage.Text.Should().NotBeEmpty();
    }


    private bool IsElementPresent(By by)
    {
        try
        {
            driver.FindElement(by);
            return true;
        }
        catch (NoSuchElementException)
        {
            return false;
        }
    }

    private bool IsAlertPresent()
    {
        try
        {
            driver.SwitchTo().Alert();
            return true;
        }
        catch (NoAlertPresentException)
        {
            return false;
        }
    }

    private string CloseAlertAndGetItsText()
    {
        try
        {
            IAlert alert = driver.SwitchTo().Alert();
            string alertText = alert.Text;
            if (acceptNextAlert)
            {
                alert.Accept();
            }
            else
            {
                alert.Dismiss();
            }
            return alertText;
        }
        finally
        {
            acceptNextAlert = true;
        }
    }
}