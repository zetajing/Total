using System;
using System.Reflection;
using InduLink.Mes;
using InduLinkDemo.Helpers;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
namespace InduLink.Tests
{
    [TestFixture]
    public sealed class MesDemoConfigurationTests
    {
        [TestCase("NoiseCheck", true, 0, "10")]
        [TestCase("NoiseReport", false, 2, "10")]
        [TestCase("LeakCheck", true, 0, "11")]
        [TestCase("LeakReport", false, 1, "11")]
        [TestCase("MarkCheck", true, 0, "12")]
        [TestCase("MarkReport", false, 0, "12")]
        public void StationTemplatesMatchCheckAndReportContracts(string name, bool check, int detailCount, string station)
        {
            // 用固定时间检查 JSON 字段、类型及路由，联调模板应默认指向本机。
            var template = MesStationTemplates.Create(name, new DateTime(2026, 11, 23, 12, 30, 0));
            var config = MesDemoJson.ParseConfiguration(template.Configuration);
            var payload = JObject.Parse(template.Payload);

            Assert.That(new Uri(config.Options.BaseUrl).IsLoopback, Is.True);
            Assert.That(config.Options.MaxRetries, Is.Zero);
            Assert.That(config.Endpoint, Is.EqualTo(check ? "/AddEquipInfo/check" : "/AddEquipInfo"));
            Assert.That(config.BusinessCodeField, Is.EqualTo("code"));
            Assert.That(config.BusinessSuccessCode, Is.EqualTo("0"));
            Assert.That((string)payload["StationCodeNo"], Does.EndWith(station));
            Assert.That(payload["IsReject"].Type, Is.EqualTo(JTokenType.Boolean));
            if (check)
            {
                Assert.That(payload.Count, Is.EqualTo(6));
                Assert.That(payload["DetailTable"], Is.Null);
                return;
            }

            Assert.That((string)payload["ChildPartCode"], Is.EqualTo((string)payload["BarCode"]));
            Assert.That((string)payload["MainPartCode"], Is.EqualTo(station == "12" ? "DEMO-FINISHED-BARCODE" : "DEMO-BARCODE"));
            Assert.That((string)payload["StartTime"], Is.EqualTo("2026-11-23 12:29:55"));
            Assert.That((string)payload["EndTime"], Is.EqualTo("2026-11-23 12:30:00"));
            Assert.That((bool)payload["IsCheckRepeat"], Is.True);
            var details = (JArray)payload["DetailTable"];
            Assert.That(details.Count, Is.EqualTo(detailCount));
            foreach (var detail in details)
                Assert.That(detail["value"].Type, Is.EqualTo(JTokenType.String));
        }

        [Test]
        public void LegacyClientConfigurationDoesNotRequireBusinessResult()
        {
            var config = MesDemoJson.ParseConfiguration(MesDemoJson.CreateDefaultConfiguration());
            Assert.That(config.BusinessCodeField, Is.Null);
            Assert.That(config.Endpoint, Is.EqualTo("/upload"));
        }

        [Test]
        public void DemoReceiverConfigurationDefaultsLegacyBodyTimeoutToFiveSeconds()
        {
            var demoJsonType = Type.GetType(
                "InduLinkDemo.Helpers.MesDemoJson, InduLinkDemo",
                true);
            var createDefault = demoJsonType.GetMethod(
                "CreateDefaultReceiverConfiguration",
                BindingFlags.Static | BindingFlags.Public);
            var parse = demoJsonType.GetMethod(
                "ParseReceiverConfiguration",
                BindingFlags.Static | BindingFlags.Public);
            Assert.That(createDefault, Is.Not.Null);
            Assert.That(parse, Is.Not.Null);

            var template = (string)createDefault.Invoke(null, null);
            Assert.That(template, Does.Contain("\"requestBodyTimeoutMilliseconds\": 5000"));

            const string legacyConfiguration =
                "{\"listenPrefix\":\"http://127.0.0.1:8081/mes/\"," +
                "\"maxConcurrentRequests\":1,\"maxRequestContentBytes\":1024," +
                "\"handlerTimeoutMilliseconds\":1000,\"responseStatusCode\":200," +
                "\"responseJson\":{}}";
            var parsed = parse.Invoke(null, new object[] { legacyConfiguration });
            var optionsProperty = parsed.GetType().GetProperty("Options");
            Assert.That(optionsProperty, Is.Not.Null);
            var parsedOptions = (MesJsonReceiverOptions)optionsProperty.GetValue(parsed, null);
            Assert.That(parsedOptions.RequestBodyTimeoutMilliseconds, Is.EqualTo(5000));
        }

    }
}
