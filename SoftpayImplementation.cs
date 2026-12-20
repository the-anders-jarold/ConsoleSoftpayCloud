using System;
using System.ComponentModel;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq.Expressions;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using System.Web;

namespace ConsoleSoftpayCloud
{
    public class SoftpayImplementation : INotifyPropertyChanged, ISoftpayImplementation
    {
        IConfigService configService;
        ICloudConnectService cloudConnectService;
        public string BaseUrl { get; set; }
        public string TransactionUri { get; set; }
        private string merchantReference = string.Empty;
        public string MerchantReference
        {
            get { return merchantReference; }
            set
            {
                if (0 != value.CompareTo(merchantReference))
                {
                    configService.StoreValue(ConfigService.AppSettings.MerchantReference, value);
                    merchantReference = value;
                }
            }
        }
        private string storeId = string.Empty;
        public string StoreId
        {
            get { return storeId; }
            set
            {
                if (0 != value.CompareTo(storeId))
                {
                    configService.StoreValue(ConfigService.AppSettings.StoreId, value);
                    storeId = value;
                }
            }
        }
        private string appId = string.Empty;
        public string AppId
        {
            get { return appId; }
            set
            {
                if (0 != value.CompareTo(appId))
                {
                    configService.StoreValue(ConfigService.AppSettings.AppId, value);
                    AppId = value;
                }
            }
        }
        private string asseccToken = string.Empty;
        public string AccessToken
        {
            get { return cloudConnectService.AccessTokenObject.Token; }
            set
            {
                if (0 != value.CompareTo(appId))
                {
                    configService.StoreValue(ConfigService.AppSettings.AppId, value);
                    AppId = value;
                }

            }
        }
        private string currentRequestId = string.Empty;

        public string CurrentRequestId { get; set; }
        public string JsonResult { get; set; } // to show
        public string TransactionResult { get; set; }
        public string FailureMessage { get; set; }
        public class DisplayMessage
        {
            public ConsoleColor ConsoleColor { get; set; }
            public string Message { get; set; }
        };
        DisplayMessage ToDisplay { get; set; }

        public event PropertyChangedEventHandler? PropertyChanged;

        internal SoftpayImplementation(IConfigService cfg, ICloudConnectService connectService)
        {
            configService = cfg;
            cloudConnectService = connectService;
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;
        }
        public void Init()
        {
            merchantReference = configService.GetValue(ConfigService.AppSettings.MerchantReference);
            storeId = configService.GetValue(ConfigService.AppSettings.StoreId);
            appId = configService.GetValue(ConfigService.AppSettings.AppId);
            BaseUrl = configService.GetValue(ConfigService.AppSettings.BaseURL);
            TransactionUri = configService.GetValue(ConfigService.AppSettings.TransactionsUri);
        }
        public bool AddSecrets(string id, string secret)
        {
            configService?.StoreValue(ConfigService.AppSettings.ClientId, id);
            configService?.StoreValue(ConfigService.AppSettings.Secret, secret);
            return true;
        }
        public bool HasSecret()
        {
            return (configService?.GetValue(ConfigService.AppSettings.ClientId) != string.Empty &&
                configService?.GetValue(ConfigService.AppSettings.Secret) != string.Empty);
        }
        public bool HasAccessToken()
        {
            return (cloudConnectService?.IsAccessTokenValid ?? false);
        }
        public async Task<bool> RetrieveAccessToken()
        {
            return await cloudConnectService?.RetrieveAccessToken();
        }
        public async Task<bool> GetMerchantsAsync()
        {
            NameValueCollection query = HttpUtility.ParseQueryString(string.Empty);
            query["page"] = "0";
            query["size"] = "20";

            SoftpayRequest request = new SoftpayRequest.SoftpayRequestBuilder()
                .SetBaseUrl(configService?.GetValue(ConfigService.AppSettings.BaseURL))
                .SetUri(configService?.GetValue(ConfigService.AppSettings.MerchantUri))
                .SetQuery(query)
                .SetAccessToken(cloudConnectService.AccessTokenObject.Token)
                .Build();

            var response = await request.SendAsync();
            string responsestring = await response.Content.ReadAsStringAsync();
            JsonDocument jdoc = JsonDocument.Parse(responsestring);
            var options = new JsonSerializerOptions() { WriteIndented = true };

            JsonResult = JsonSerializer.Serialize(jdoc.RootElement, options);
            RaisePropertyChanged(nameof(JsonResult)); 

            return true;
        }
        public async Task<bool> GetStoresAsync()
        {
            NameValueCollection query = HttpUtility.ParseQueryString(string.Empty);
            query["page"] = "0";
            query["size"] = "20";

            SoftpayRequest request = new SoftpayRequest.SoftpayRequestBuilder()
                .SetBaseUrl(configService?.GetValue(ConfigService.AppSettings.BaseURL))
                .SetUri("/api-gateway/v3/api/cloud/stores")
                .SetQuery(query)
                .SetAccessToken(cloudConnectService.AccessTokenObject.Token)
                .SetMerchantReference(MerchantReference)
                .Build();

            var response = await request.SendAsync();
            string responsestring = await response.Content.ReadAsStringAsync();
            JsonDocument jdoc = JsonDocument.Parse(responsestring);
            var options = new JsonSerializerOptions() { WriteIndented = true, };

            JsonResult = JsonSerializer.Serialize(jdoc.RootElement, options);
            RaisePropertyChanged(nameof(JsonResult)); Console.WriteLine();


            return true;
        }
        public async Task<bool> GetTerminalsAsync(string storeid)
        {
            NameValueCollection query = HttpUtility.ParseQueryString(string.Empty);
            query["page"] = "0";
            query["size"] = "20";

            SoftpayRequest request = new SoftpayRequest.SoftpayRequestBuilder()
                .SetBaseUrl(configService?.GetValue(ConfigService.AppSettings.BaseURL))
                .SetUri($"/api-gateway/v3/api/cloud/stores/{storeid}/terminals")
                .SetQuery(query)
                .SetAccessToken(cloudConnectService.AccessTokenObject.Token)
                .SetMerchantReference(MerchantReference)
                .Build();

            var response = await request.SendAsync();
            string responsestring = await response.Content.ReadAsStringAsync();
            try
            {
                JsonDocument jdoc = JsonDocument.Parse(responsestring);
                var options = new JsonSerializerOptions() { WriteIndented = true };

                JsonResult = JsonSerializer.Serialize(jdoc.RootElement, options);
                RaisePropertyChanged(nameof(JsonResult)); Console.WriteLine();
            }
            catch (Exception e)
            {
                FailureMessage = responsestring;
                RaisePropertyChanged(nameof(FailureMessage));
            }

            return true;
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="amount"></param>
        /// <returns></returns>
        public async Task<bool> MakePayment(int amount)
        {
            string requestId = await CreatePayment();
            if (string.IsNullOrEmpty(requestId))
                return false;

            CurrentRequestId = requestId;

            var builder = new PaymentRequest.PaymentRequestBuilder(this);
            var request = builder.SetRequestId(requestId)
                .SetAmount(amount)
                .SetCurrenceyCode("SEK")
                .SetPosReferenceNumber($"AJTEST{DateTime.Now.ToString("HHmmss")}")
                .SetTipPrompt(false)
                .Build();

            var response = await request.SendAsync();
            string responsestring = await response.Content.ReadAsStringAsync();
            JsonNicely(responsestring);

            return true;
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="amount"></param>
        /// <returns></returns>
        public async Task<bool> MakePaymentPollResult(int amount)
        {
            string requestId = await CreatePayment();
            if (string.IsNullOrEmpty(requestId))
                return false;

            CurrentRequestId = requestId;

            var builder = new PaymentRequest.PaymentRequestBuilder(this);
            var request = builder.SetRequestId(requestId)
                .SetAmount(amount)
                .SetCurrenceyCode("SEK")
                .Build();

            var response = await request.SendAsync();
            string responsestring = await response.Content.ReadAsStringAsync();
            Console.WriteLine(responsestring);

            bool xit = false;
            do
            {
                Task.Delay(300);
                string jsonresponse = await GetTransactionStatus();
                JsonDocument jdoc = JsonDocument.Parse(jsonresponse);
                if (jdoc.RootElement.TryGetProperty("state", out JsonElement state))
                {
                    xit = (0 == state.ToString().CompareTo("COMPLETED"));
                }

            } while (!xit);

            await GetReceipt();

            return true;
        }
        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public async Task<string> GetTransactionStatus()
        {
            var request = new TransactionRequest.TransactionRequestBuilder(this)
                .SetRequestId(CurrentRequestId)
                .Build();

            var response = await request.SendAsync();
            string responsestring = await response.Content.ReadAsStringAsync();
            JsonNicely(responsestring);

            return responsestring;
        }
        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public async Task<bool> GetReceipt()
        {
            var request = new ReceiptRequest.ReceiptRequestBuilder(this)
                .SetRequestId(CurrentRequestId)
                .Build();

            var response = await request.SendAsync();
            string responsestring = await response.Content.ReadAsStringAsync();
            JsonNicely(responsestring);

            return true;
        }
        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public async Task<bool> AbortAsync()
        {
            if (CurrentRequestId != string.Empty)
            {
                var request = new AbortRequest.AbortRequestBuilder(this)
                    .SetRequestId(CurrentRequestId)
                    .Build();
                var response = await request.SendAsync();
                string responsestring = await response.Content.ReadAsStringAsync();
                JsonNicely(responsestring);
            }
            return true;
        }
        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        protected async Task<string> CreatePayment()
        {
            string result = string.Empty;

            var builder = new TransactionRequest.TransactionRequestBuilder(this)
                   .SetMethod(HttpMethod.Post);
            
                var json = JsonSerializer.Serialize(
                new ConsoleSoftpayCloud.model.CreateTransaction() { Action = "PAYMENT" },
                new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                });

            SoftpayRequest request = builder.SetContent(json).Build();

            var response = await request.SendAsync();
            string responsestring = await response.Content.ReadAsStringAsync();
            Console.WriteLine(responsestring);
            try
            {
                JsonDocument jdoc = JsonDocument.Parse(responsestring);
                jdoc.RootElement.TryGetProperty("requestId", out JsonElement requestId);

                result = requestId.ToString() ?? string.Empty;
            }
            catch (Exception e)
            {
                ConsoleUI.DisplayFailureMessage($"Failed to get request Id: {responsestring}");
            }
            return result;
        }
        protected void JsonNicely(string json)
        {
            try
            {
                JsonDocument jdoc = JsonDocument.Parse(json);
                var options = new JsonSerializerOptions() { WriteIndented = true };
                JsonResult = JsonSerializer.Serialize(jdoc.RootElement, options);
                RaisePropertyChanged(nameof(JsonResult));
            }
            catch (Exception e)
            {
                FailureMessage = json;
                RaisePropertyChanged(nameof(FailureMessage));
            }

        }
        protected async Task EnableAbortWhileWaiting(Task aTask)
        {
            Console.ForegroundColor = ConsoleUI.AbortColor;
            ConsoleUI.DisplayAnyKey("Processing. Press any key to abort.");
            while (!aTask.IsCompleted)
            {
                if (Console.KeyAvailable)
                {
                    ConsoleUI.DisplayInfoMessage("Abort requested...");
                    ConsoleKeyInfo keyInfo = Console.ReadKey(intercept: true);
                    await AbortAsync();
                }
                Task.Delay(100); // Adjust the delay as needed

            }
            ConsoleUI.DisplayInfoMessage("Task completed.");
        }
        private void RaisePropertyChanged(string propertyName)
        {
            // take a copy to prevent thread issues
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

    }
}