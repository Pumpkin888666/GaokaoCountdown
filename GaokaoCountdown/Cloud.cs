using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.Http;
using System.Net.Http.Json;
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
    }
}
