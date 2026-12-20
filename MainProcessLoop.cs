namespace ConsoleSoftpayCloud
{
    using MenuBuilder;
    using System.ComponentModel;
    using System.Configuration;
    using System.Threading.Tasks;

   
    internal class MainProcessLoop: INotifyPropertyChanged
    {
        readonly SoftpayImplementation impl;
        private enum MenuOptions
        {
            UpdateAccessToken,
            GetMerchants,
            GetStores,
            GetTerminals,
            UseAppId,
            MakePayment,
            MakePaymentPoll,
            Abort,
            GetTransactionStatus,
            GetReceipt,
            Exit
        }
        private List<string> menuOptions = new List<string> (){ 
            "Update Access Token",
            "Get Merchants",
            "Get Stores",
            "Get Terminals",
            "Use AppId",
            "Make Payment",
            "Make Payment n poll",
            "Abort",
            "Get TransactionStatus",
            "Get Receipt",
            "Exit" 
        };

        public event PropertyChangedEventHandler? PropertyChanged;

        public MainProcessLoop(SoftpayImplementation softpayimpl)
        {
            impl = softpayimpl;
            impl.PropertyChanged += Impl_PropertyChanged;
        }

        private void Impl_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            switch (e.PropertyName)
            {
                case nameof(impl.JsonResult):
                    ConsoleUI.DisplaySuccessMessage(impl.JsonResult);
                    break;
                case nameof(impl.FailureMessage):
                    ConsoleUI.DisplayFailureMessage(impl.FailureMessage);
                    break;
                case nameof

            };
            
        }

        public async Task Run()
        {
            CancellationTokenSource cts = new CancellationTokenSource();

            Console.Clear();

            Task task;

            (int left, int top) cursorBelowLastResult = (0, 0);
            int menuSelection = -1;
            (int left, int top) cursorPosition = (0, menuOptions.Count + 2); // Initial cursor position below the menu
            while (menuSelection != menuOptions.Count - 1) // Loop until 'Exit' is selected
            {
                var menu = new Menu(menuOptions.ToArray(),1, 1);
                menu.ModifyMenuLeftJustified();
                Console.CursorVisible = false;
            
                if (menuSelection != -1)
                {
                    cursorBelowLastResult = Console.GetCursorPosition();
                    ConsoleUI.DisplayAnyKey();
                    Console.ForegroundColor = ConsoleUI.MenuColor;
                    Console.ReadKey();
                    ScrollToTop();
                    Console.SetCursorPosition(0, 0); 
                    for (int i = 0; i < menuOptions.Count + 3; i++) // Clear the area below the menu
                    {
                        Console.SetCursorPosition(0, i);
                        Console.WriteLine(new string(' ', Console.WindowWidth)); // Clear the line
                    }
                }
                menuSelection = menu.RunMenu();
                Console.CursorLeft = cursorPosition.left;  
                Console.CursorTop = cursorPosition.top;
                Console.WriteLine(menuOptions[menuSelection] + "                   ");
                Console.CursorVisible = true;

                switch (menuSelection)
                {
                    case (int)MenuOptions.UpdateAccessToken:
                        ConsoleUI.DisplayInfoMessage("Update Access Token");
                        await impl.RetrieveAccessToken();
                        break;

                    case (int)MenuOptions.GetMerchants:
                        ConsoleUI.DisplayInfoMessage("Get Merchants");
                        await impl.GetMerchantsAsync();
                        break;

                    case (int)MenuOptions.GetStores:
                        ConsoleUI.DisplayQueryMessage("Enter Merchant Reference:");
                        string merchantref = QueryHandler.GetValueOrDefault<string>("MerchantRefernce: ", 
                                                    impl.MerchantReference);
                        impl.MerchantReference = merchantref ?? "";
                        await impl.GetStoresAsync();
                        break;

                    case (int)MenuOptions.GetTerminals:
                        ConsoleUI.DisplayQueryMessage("Enter StoreId:");
                        string storeid = QueryHandler.GetValueOrDefault<string>("Store Id:", impl.StoreId);
                        impl.StoreId = storeid ?? "";
                        await impl.GetTerminalsAsync(storeid);
                        break;

                    case (int)MenuOptions.UseAppId:
                        string appid = QueryHandler.GetValueOrDefault<string>("AppId to use:", impl.AppId);
                        impl.AppId = appid ?? "";
                        break;
                    case (int)MenuOptions.MakePayment:
                        ConsoleUI.DisplayInfoMessage($"Merchant reference: {impl.MerchantReference}");
                        ConsoleUI.DisplayInfoMessage($"Store Id: {impl.StoreId}");
                        ConsoleUI.DisplayInfoMessage($"App Id:   {impl.AppId}");
                        if (string.IsNullOrEmpty(impl.AppId) || string.IsNullOrEmpty(impl.MerchantReference))
                        {
                            ConsoleUI.DisplayFailureMessage("Missing MerchantReference or AppId");
                        } 
                        else
                        {
                            int amount = GetAmountFromUser();
                            impl.MakePayment(amount);
                        }
                        break;
                    case (int)MenuOptions.MakePaymentPoll:
                        ConsoleUI.DisplayInfoMessage($"Merchant reference: {impl.MerchantReference}");
                        ConsoleUI.DisplayInfoMessage($"Store Id: {impl.StoreId}");
                        ConsoleUI.DisplayInfoMessage($"App Id:   {impl.AppId}");
                        if (string.IsNullOrEmpty(impl.AppId) || string.IsNullOrEmpty(impl.MerchantReference))
                        {
                            ConsoleUI.DisplayFailureMessage("Missing MerchantReference or AppId");
                        }
                        else
                        {
                            int amount = GetAmountFromUser();
                            impl.MakePaymentPollResult(amount);
                        }
                        break;
                    case (int)MenuOptions.Abort:
                            impl.AbortAsync();
                            break;

                        case (int)MenuOptions.GetTransactionStatus:
                            Console.SetCursorPosition(0, cursorBelowLastResult.top);
                            impl.GetTransactionStatus();
                            break;

                        case (int)MenuOptions.GetReceipt:
                            Console.SetCursorPosition(0, cursorBelowLastResult.top);
                            impl.GetReceipt();
                            break;

                        case (int)MenuOptions.Exit:
                            // Exit option
                            ConsoleUI.DisplayInfoMessage("Exit");
                            ConsoleUI.DisplayInfoMessage("Exiting the application...");
                            Console.ResetColor();
                            break;

                        default:
                            ConsoleUI.DisplayFailureMessage("Invalid selection. Please try again.");
                            break;
                        }
            }
        }

       
        static int GetAmountFromUser()
        {
            ConsoleUI.DisplayQueryMessage("Enter amount:".PadRight(Console.WindowWidth - 1));
            string? amountInput = Console.ReadLine();
            if (int.TryParse(amountInput, out int amount))
            {
                return amount;
            }
            else
            {
                ConsoleUI.DisplayFailureMessage("Invalid amount. Please enter a valid integer value.");
                return GetAmountFromUser(); // Recursive call until a valid amount is entered
            }
        }
        protected string GetTransactionIdFromUser()
        {
            ConsoleUI.DisplayQueryMessage("Enter transaction ID:");
            string? transactionId = Console.ReadLine();
            return transactionId;
        }
        private void RaisePropertyChanged(string propertyName)
        {
            // take a copy to prevent thread issues
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        static void ScrollToTop()
        {
            (int left, int top) cursorPosition = Console.GetCursorPosition();
            for (int i = cursorPosition.top; i > 1; i--)
            {
                Console.WriteLine();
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
                    await impl.AbortAsync();
                }
                Task.Delay(100); // Adjust the delay as needed

            }
            ConsoleUI.DisplayInfoMessage("Task completed.");
        }

    } //class
} //namespace
