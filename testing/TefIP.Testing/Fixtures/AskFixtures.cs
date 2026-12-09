namespace TefIP.Testing.Fixtures;

public static class AskFixtures
{
    public const string Answer = """{"id":1,"value":"Joao da Silva"}""";

    public const string Answers = """[{"id":1,"value":"Joao"},{"id":2,"value":"2"}]""";

    public const string Cancelled = """{"code":499,"message":"Pergunta cancelada"}""";

    public const string CancelSuccess = """{"message":"Pergunta cancelada com sucesso"}""";

    public static AskQuestion NameQuestion() => new() { Id = 1, Question = "Qual o seu nome?", Type = QuestionType.Text, Required = true };

    public static AskQuestion ChoiceQuestion() =>
        new() { Id = 2, Type = QuestionType.Button, Options = [new AskOption(1, "Sim"), new AskOption(2, "Não", "nao")] };

    public static AskParameters AllParameters() => new()
    {
        ButtonText = "Confirmar",
        ShowCancelButton = true,
        ButtonCancelText = "Voltar",
        ShowSuccessMessage = true,
        SuccessMessage = "Pronto",
        SuccessMessageInterval = 2000,
        ConfirmAnswer = false,
    };

    public static AskQuestion[] AllQuestions() =>
    [
        NameQuestion() with { MinLength = 2, MaxLength = 40, DefaultValue = "Maria", ErrorMessage = "Informe o nome", Regex = "^[A-Za-z ]+$" },
        ChoiceQuestion(),
        new() { Id = 3, Question = "Documento", Type = QuestionType.CpfOrCnpj, Mask = "###.###.###-##" },
    ];
}
