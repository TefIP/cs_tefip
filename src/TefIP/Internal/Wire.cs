namespace TefIP.Internal;

internal static class Wire
{
    internal static readonly WireValues<TransactionType> TransactionTypes = new(
        (TransactionType.Money, "01"),
        (TransactionType.Credit, "03"),
        (TransactionType.Debit, "04"),
        (TransactionType.VoucherFood, "10"),
        (TransactionType.VoucherMeal, "11"),
        (TransactionType.VoucherFuel, "13"),
        (TransactionType.Pix, "17"));

    internal static readonly WireValues<CardPaymentType> CardPaymentTypes = new(
        (CardPaymentType.Credit, "03"),
        (CardPaymentType.Debit, "04"),
        (CardPaymentType.VoucherFood, "10"),
        (CardPaymentType.VoucherMeal, "11"),
        (CardPaymentType.VoucherFuel, "13"),
        (CardPaymentType.Pix, "17"));

    internal static readonly WireValues<SalePaymentType> SalePaymentTypes = new(
        (SalePaymentType.Money, "01"),
        (SalePaymentType.Credit, "03"),
        (SalePaymentType.Debit, "04"),
        (SalePaymentType.Gift, "05"),
        (SalePaymentType.VoucherFood, "10"),
        (SalePaymentType.VoucherMeal, "11"),
        (SalePaymentType.VoucherFuel, "13"),
        (SalePaymentType.Pix, "17"),
        (SalePaymentType.Unknown, "99"));

    internal static readonly WireValues<InstallmentType> InstallmentTypes = new(
        (InstallmentType.Single, "single"),
        (InstallmentType.Seller, "seller"),
        (InstallmentType.Buyer, "buyer"));

    internal static readonly WireValues<PaymentMethod> PaymentMethods = new(
        (PaymentMethod.Credit, "credit"),
        (PaymentMethod.Debit, "debit"),
        (PaymentMethod.Pix, "pix"),
        (PaymentMethod.Money, "money"),
        (PaymentMethod.VoucherFood, "voucherFood"),
        (PaymentMethod.VoucherMeal, "voucherMeal"),
        (PaymentMethod.VoucherFuel, "voucherFuel"),
        (PaymentMethod.Gift, "gift"),
        (PaymentMethod.VeroWallet, "veroWallet"),
        (PaymentMethod.Unknown, "unknown"),
        (PaymentMethod.Adm, "adm"),
        (PaymentMethod.Cancel, "cancel"),
        (PaymentMethod.CancelDigitalWallet, "cancelDigitalWallet"));

    internal static readonly WireValues<TransactionStatus> TransactionStatuses = new(
        (TransactionStatus.Pending, "pending"),
        (TransactionStatus.Paid, "paid"),
        (TransactionStatus.Cancelled, "cancelled"),
        (TransactionStatus.Unknown, "unknown"));

    internal static readonly WireValues<TransactionOrigin> TransactionOrigins = new(
        (TransactionOrigin.Api, "api"),
        (TransactionOrigin.Terminal, "terminal"));

    internal static readonly WireValues<CardType> CardTypes = new(
        (CardType.Payment, "payment"),
        (CardType.Reversal, "reversal"),
        (CardType.PrintText, "print_text"),
        (CardType.PrintImage, "print_image"),
        (CardType.PrintXml, "print_xml"),
        (CardType.PrintAcbr, "print_acbr"),
        (CardType.Ask, "ask"),
        (CardType.AskForm, "ask_form"),
        (CardType.Notification, "notification"),
        (CardType.DisplayText, "display_text"),
        (CardType.DisplayImage, "display_image"));

    internal static readonly WireValues<CardStatus> CardStatuses = new(
        (CardStatus.Pending, "pending"),
        (CardStatus.Executing, "executing"),
        (CardStatus.Completed, "completed"),
        (CardStatus.Reversed, "reversed"),
        (CardStatus.Cancelled, "cancelled"));

    internal static readonly WireValues<CardAttemptOutcome> CardAttemptOutcomes = new(
        (CardAttemptOutcome.InFlight, "inFlight"),
        (CardAttemptOutcome.Succeeded, "succeeded"),
        (CardAttemptOutcome.Failed, "failed"),
        (CardAttemptOutcome.Interrupted, "interrupted"));

    internal static readonly WireValues<CarouselTransition> CarouselTransitions = new(
        (CarouselTransition.Fade, "fade"),
        (CarouselTransition.Slide, "slide"),
        (CarouselTransition.None, "none"));

    internal static readonly WireValues<QuestionType> QuestionTypes = new(
        (QuestionType.List, "LIST"),
        (QuestionType.Button, "BUTTON"),
        (QuestionType.Text, "TEXT"),
        (QuestionType.Phone, "PHONE"),
        (QuestionType.Number, "NUMBER"),
        (QuestionType.Cpf, "CPF"),
        (QuestionType.Cnpj, "CNPJ"),
        (QuestionType.CpfOrCnpj, "CPFORCNPJ"),
        (QuestionType.Email, "EMAIL"),
        (QuestionType.Cep, "CEP"),
        (QuestionType.Date, "DATE"),
        (QuestionType.Time, "TIME"),
        (QuestionType.Money, "MONEY"),
        (QuestionType.Regex, "REGEX"));

    internal static readonly WireValues<LogLevel> LogLevels = new(
        (LogLevel.Fatal, "fatal"),
        (LogLevel.Error, "error"),
        (LogLevel.Warning, "warning"),
        (LogLevel.Info, "info"),
        (LogLevel.Trace, "trace"),
        (LogLevel.Path, "path"),
        (LogLevel.Debug, "debug"));

    internal static readonly WireValues<LogSource> LogSources = new(
        (LogSource.App, "app"),
        (LogSource.Router, "router"),
        (LogSource.Http, "http"),
        (LogSource.Relay, "relay"));

    internal static readonly WireValues<QrCodeLevel> QrCodeLevels = new(
        (QrCodeLevel.Low, "L"),
        (QrCodeLevel.Medium, "M"),
        (QrCodeLevel.Quartile, "Q"),
        (QrCodeLevel.High, "H"));

    internal static readonly WireValues<TextAlignment> TextAlignments = new(
        (TextAlignment.Left, "0"),
        (TextAlignment.Center, "1"),
        (TextAlignment.Right, "2"));
}
