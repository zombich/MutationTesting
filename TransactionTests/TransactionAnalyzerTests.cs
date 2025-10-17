using TransactionLib;

public class TransactionAnalyzerTests
{
    [Fact]
    public void RejectsUnknownTransactionType()
    {
        var tx = new Transaction
        {
            Amount = 100,
            Kind = TransactionKind.Unknown,
            Timestamp = DateTime.Now
        };

        Assert.StartsWith("Ошибка", TransactionAnalyzer.AnalyzeTransaction(tx));
    }

    [Theory]
    [InlineData(15)]
    [InlineData(11)]
    public void RejectsTooManyTransactionsForNonVip(int dailyTransactionCount)
    {
        var tx = new Transaction
        {
            Amount = 100,
            Kind = TransactionKind.Deposit,
            DailyTransactionCount = dailyTransactionCount,
            IsVipClient = false
        };

        Assert.Contains("превышено количество", TransactionAnalyzer.AnalyzeTransaction(tx));
    }

    [Fact]
    public void AllowsVipToTransferLargeExternal()
    {
        var tx = new Transaction
        {
            Amount = 2_000_000,
            Kind = TransactionKind.Transfer,
            IsInternal = false,
            IsVipClient = true
        };

        Assert.Equal("Транзакция допустима.", TransactionAnalyzer.AnalyzeTransaction(tx));
    }

    [Fact]
    public void AppliesCommissionForNonVipCurrentToSaving()
    {
        var tx = new Transaction
        {
            Amount = 1000,
            Kind = TransactionKind.Transfer,
            FromAccountType = "Текущий",
            ToAccountType = "Сберегательный",
            IsInternal = false,
            IsVipClient = false
        };

        Assert.StartsWith("Комиссия", TransactionAnalyzer.AnalyzeTransaction(tx));
    }

    [Fact]
    public void RejectsDailySumExceededForNonVip()
    {
        var tx = new Transaction
        {
            Amount = 300_000,
            Kind = TransactionKind.Transfer,
            DailyTransactionTotal = 200_001,
            IsVipClient = false
        };

        Assert.StartsWith("Ограничение: превышена", TransactionAnalyzer.AnalyzeTransaction(tx));
    }

    [Fact]
    public void RejectsLargeAtmTransfer()
    {
        var tx = new Transaction
        {
            Amount = 150_000,
            Kind = TransactionKind.Transfer,
            Channel = "ATM",
            IsInternal = true
        };

        Assert.StartsWith("Ограничение: банкоматы", TransactionAnalyzer.AnalyzeTransaction(tx));
    }

    [Theory]
    [InlineData(500_000, false, 10, 0, "Office", "vipka", "vipka", "12/10/25", TransactionKind.Transfer, false)]
    [InlineData(200_000, false, 10, 0, "Office", "vipka", "user", "13/10/25", TransactionKind.Withdrawal, false)]
    [InlineData(100_000, true, 10, 0, "ATM", "vipka", "user", "15/10/25", TransactionKind.Transfer, false)]
    [InlineData(1_000_000, false, 10, -1_000_000, "Office", "vipka", "vipka", "11/10/25", TransactionKind.Transfer, false)]
    public void AllowsTransactionWithCorrectData(decimal amount, bool isVipClient, int dailyTransactionCount, int dailyTransactionTotal, string channel, string fromAccountType, string toAccountType, string timestamp, TransactionKind transactionKind, bool isInternal)
    {
        var tx = new Transaction
        {
            Amount = amount,
            Kind = transactionKind,
            IsInternal = isInternal,
            IsVipClient = isVipClient,
            Channel = channel,
            DailyTransactionCount = dailyTransactionCount,
            DailyTransactionTotal = dailyTransactionTotal,
            FromAccountType = fromAccountType,
            ToAccountType = toAccountType,
            Timestamp = DateTime.Parse(timestamp)
        };

        Assert.Equal("Транзакция допустима.", TransactionAnalyzer.AnalyzeTransaction(tx));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    public void RejectsIncorrectAmount(decimal amount)
    {
        var tx = new Transaction
        {
            Amount = amount,
            Kind = TransactionKind.Deposit,
            IsVipClient = false,
            Channel = "Web",
            Timestamp = DateTime.Now
        };

        Assert.StartsWith("Ошибка", TransactionAnalyzer.AnalyzeTransaction(tx));
    }

    [Fact]
    public void RejectsMajorTransferNonInternalForNonVip()
    {
        var tx = new Transaction
        {
            Amount = 1_000_001,
            Kind = TransactionKind.Transfer,
            DailyTransactionTotal = -1000000,
            IsInternal = false,
            IsVipClient = false,
            Channel = "Web",
            Timestamp = DateTime.Now
        };
        Assert.StartsWith("Отклонено", TransactionAnalyzer.AnalyzeTransaction(tx));
    }

    [Theory]
    [InlineData("Web", "12/10/25")]
    [InlineData("Mobile", "11/10/25")]
    public void RejectsOnlineTransfersInWeekendsWithDifferentChannels(string channel, string timestamp)
    {
        var tx = new Transaction
        {
            Amount = 1_000,
            Kind = TransactionKind.Transfer,
            IsInternal = true,
            IsVipClient = true,
            Channel = channel,
            Timestamp = DateTime.Parse(timestamp),
            FromAccountType = "Vip",
            ToAccountType = "User"
        };
        Assert.StartsWith("Ошибка", TransactionAnalyzer.AnalyzeTransaction(tx));
    }

    [Theory]
    [InlineData("Web", "13/10/25")]
    [InlineData("Mobile", "14/10/25")]
    public void AllowsOnlineTransfersInWeekdaysWithDifferentChannels(string channel, string timestamp)
    {
        var tx = new Transaction
        {
            Amount = 1_000,
            Kind = TransactionKind.Transfer,
            IsInternal = true,
            IsVipClient = true,
            Channel = channel,
            Timestamp = DateTime.Parse(timestamp),
            FromAccountType = "Vip",
            ToAccountType = "User"
        };
        
        Assert.Equal("Транзакция допустима.", TransactionAnalyzer.AnalyzeTransaction(tx));
    }


    [Fact]
    public void RejectsWithdrawWithWeb()
    {
        var tx = new Transaction
        {
            Amount = 1_000,
            Kind = TransactionKind.Withdrawal,
            IsInternal = true,
            IsVipClient = true,
            Channel = "Web",
            Timestamp = DateTime.Now,
        };
        Assert.StartsWith("Отклонено", TransactionAnalyzer.AnalyzeTransaction(tx));
    }

    [Fact]
    public void RejectsLargeWithdrawForNonVip()
    {
        var tx = new Transaction
        {
            Amount = 200_001,
            Kind = TransactionKind.Withdrawal,
            IsInternal = false,
            IsVipClient = false,
            Channel = "Office",
            Timestamp = DateTime.Now,
        };
        Assert.StartsWith("Ограничение", TransactionAnalyzer.AnalyzeTransaction(tx));


    }
}
