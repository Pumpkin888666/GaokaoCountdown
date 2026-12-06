using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;

namespace GaokaoCountdown
{
    /// <summary>
    /// 实现云端功能。
    /// </summary>
    internal class Cloud
    {
        private readonly static HttpClient CloudClient = new()
        {
            BaseAddress = new Uri("https://gk.pumpkin8.cn")
        };
        internal record ZWSC_REC
        {
            public required string su_cai { get; init; }
            public required string update { get; init; }
            public required string author { get; init; }
        }
        public async static Task<ZWSC_REC?> GetZWSCFromCloud()
        {
            Debug.WriteLine("Start getting zwsc from remote service.");
            try
            {
                var data = await CloudClient.GetFromJsonAsync<ZWSC_REC>("zwsc.php");
                Debug.WriteLine($"got zwsc. -> {data}");
                return data;
            }
            catch(Exception ex)
            {
                Debug.WriteLine($"got zwsc failed. -> {ex}");
                return null;
            }
        }
        public async static void DefaultStatisticAction()
        {
            if (Debugger.IsAttached) return;
            Debug.WriteLine("Start DefaultStatisticAction");
            try
            {
                MD5 md5 = MD5.Create();
                byte[] s = md5.ComputeHash(Encoding.UTF8.GetBytes($"{DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString()}"));
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < s.Length; i++)
                    sb.Append(s[i].ToString("X2"));
                Debug.WriteLine($"DefaultStatisticAction -> statistic.php?act=open&k={sb}");
                var data = await CloudClient.GetStringAsync("statistic.php?act=open&k=" + sb + $"&t={DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString()}");
                Debug.WriteLine($"DefaultStatisticAction -> {data}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"DefaultStatisticAction failed. -> {ex}");
            }
        }
    }
}
