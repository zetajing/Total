using System;
using System.Globalization;
using Newtonsoft.Json.Linq;

namespace InduLinkDemo.Helpers
{
    /// <summary>根据静音、气密、打标的接口字段生成可编辑的联调报文。</summary>
    internal static class MesStationTemplates
    {
        public static (string Configuration, string Payload) Create(string template, DateTime now)
        {
            var (station, check) = template switch
            {
                "NoiseCheck" => ("10", true),
                "NoiseReport" => ("10", false),
                "LeakCheck" => ("11", true),
                "LeakReport" => ("11", false),
                "MarkCheck" => ("12", true),
                "MarkReport" => ("12", false),
                _ => throw new ArgumentException("未知的 MES 联调模板。", nameof(template)),
            };

            // 使用本机配置和示例编号，现场编号和 MES 地址由使用者填写。
            string endpoint = check ? "/AddEquipInfo/check" : "/AddEquipInfo";
            var payload = new JObject
            {
                ["BarCode"] = "DEMO-BARCODE",
                ["FactoryCode"] = "DEMO-FACTORY",
                ["ProductLineNo"] = "DEMO-LINE",
                ["EquipNo"] = station == "10" ? "DEMO-EQUIP-10" : "DEMO-EQUIP-11",
                ["StationCodeNo"] = "DEMO-STATION-" + station,
                ["IsReject"] = false,
            };

            if (!check)
            {
                const string timeFormat = "yyyy-MM-dd HH:mm:ss";
                payload["Operator"] = "DEMO-OPERATOR";
                payload["ProductCode"] = "";
                payload["MainPartCode"] = station == "12" ? "DEMO-FINISHED-BARCODE" : payload["BarCode"].Value<string>();
                payload["ChildPartCode"] = payload["BarCode"].Value<string>();
                payload["ChildPartUUID"] = "";
                payload["StartTime"] = now.AddSeconds(-5).ToString(timeFormat, CultureInfo.InvariantCulture);
                payload["EndTime"] = now.ToString(timeFormat, CultureInfo.InvariantCulture);
                payload["Result"] = "OK";
                payload["Status"] = "1";
                payload["IsByPass"] = false;
                payload["IsCheckRepeat"] = true;
                payload["DetailTable"] = CreateDetails(station);
            }

            return (MesDemoJson.CreateConfiguration(endpoint, "code"), payload.ToString());
        }

        private static JArray CreateDetails(string station)
        {
            // 接口的 value 是字符串。静音保留两位小数，气密保留一位小数。
            switch (station)
            {
                case "10":
                    return new JArray(
                        new JObject { ["key"] = "伸展方向噪声最大值", ["value"] = "37.20" },
                        new JObject { ["key"] = "缩回方向噪声最大值", ["value"] = "38.10" });
                case "11":
                    return new JArray(new JObject { ["key"] = "泄露量", ["value"] = "0.1" });
                default:
                    return new JArray();
            }
        }
    }
}
