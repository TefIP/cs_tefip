using System;
using System.Threading.Tasks;
using TefIP.Testing;
using TefIP.Testing.Fakes;
using TefIP.Testing.Fixtures;
using Xunit;

namespace TefIP.Tests.Endpoints;

public sealed class AskEndpointTest
{
    [Fact]
    public async Task PostsTheQuestionWithEmptyParametersAndReadsTheAnswer()
    {
        var transport = new FakeTransport().ReplyJson(AskFixtures.Answer);
        var answer = await Subject.Client(transport).Ask.PostAsync(new AskRequest(AskFixtures.NameQuestion()));
        Assert.Equal("""{"parameters":{},"question":{"id":1,"question":"Qual o seu nome?","type":"TEXT","required":true}}""", transport.LastBody);
        Assert.Equal("/ask", transport.LastTarget);
        Assert.Equal(new Answer(1, "Joao da Silva", "Joao da Silva"), answer);
    }

    [Fact]
    public async Task PostsEveryParameterAndOption()
    {
        var transport = new FakeTransport().ReplyJson(AskFixtures.Answer);
        var parameters = new AskParameters
        {
            ButtonText = "Confirmar",
            ShowCancelButton = true,
            ButtonCancelText = "Voltar",
            ShowSuccessMessage = true,
            SuccessMessage = "Pronto",
            SuccessMessageInterval = 2000,
            ConfirmAnswer = false,
        };
        await Subject.Client(transport).Ask.PostAsync(new AskRequest(AskFixtures.ChoiceQuestion(), parameters));
        Assert.Equal(
            """{"parameters":{"buttonText":"Confirmar","showCancelButton":true,"buttonCancelText":"Voltar","showSuccessMessage":true,"successMessage":"Pronto","successMessageInterval":2000,"confirmAnswer":false},"question":{"id":2,"type":"BUTTON","options":[{"id":1,"name":"Sim"},{"id":2,"name":"Não","value":"nao"}]}}""",
            transport.LastBody);
    }

    [Fact]
    public async Task PostsAFormAndReadsOneAnswerPerQuestion()
    {
        var transport = new FakeTransport().ReplyJson(AskFixtures.Answers);
        var form = new AskFormRequest([AskFixtures.NameQuestion(), new AskQuestion { Id = 2, Type = QuestionType.CpfOrCnpj, Mask = "###" }]);
        var answers = await Subject.Client(transport).AskForm.PostAsync(form);
        Assert.Equal("""{"parameters":{},"questions":[{"id":1,"question":"Qual o seu nome?","type":"TEXT","required":true},{"id":2,"type":"CPFORCNPJ","mask":"###"}]}""", transport.LastBody);
        Assert.Equal("/ask/form", transport.LastTarget);
        Assert.Equal([new Answer(1, "Joao", "Joao"), new Answer(2, "2", "2")], answers);
    }

    [Fact]
    public async Task WaitsForTheOperatorBeyondTheConfiguredTimeout()
    {
        var transport = new FakeTransport().ReplyJsonAfter(TimeSpan.FromMilliseconds(300), AskFixtures.Answer).ReplyJsonAfter(TimeSpan.FromMilliseconds(300), AskFixtures.Answers);
        var client = Subject.Client(transport, timeout: TimeSpan.FromMilliseconds(50));
        Assert.Equal(1, (await client.Ask.PostAsync(new AskRequest(AskFixtures.NameQuestion()))).Id);
        Assert.Equal(2, (await client.AskForm.PostAsync(new AskFormRequest([AskFixtures.NameQuestion()]))).Count);
    }

    [Fact]
    public async Task StopsWaitingAtTheTimeoutPassedToTheCall()
    {
        var transport = new FakeTransport().Hang();
        var exception = await Assert.ThrowsAsync<TefIPRequestException>(() => Subject.Client(transport).Ask.PostAsync(new AskRequest(AskFixtures.NameQuestion()), TimeSpan.FromMilliseconds(100)));
        Assert.Equal("The request timed out after 0.1 seconds", exception.Message);
        Assert.False(exception.OutcomeUnknown);
    }

    [Fact]
    public async Task ReportsACancelledQuestionAs499()
    {
        var transport = new FakeTransport().ReplyJson(AskFixtures.Cancelled, 499);
        var exception = await Assert.ThrowsAsync<TefIPRequestException>(() => Subject.Client(transport).Ask.PostAsync(new AskRequest(AskFixtures.NameQuestion())));
        Assert.Equal(499, exception.StatusCode);
        Assert.Equal("Pergunta cancelada", exception.Message);
    }

    [Fact]
    public async Task CancelsTheQuestionOnScreen()
    {
        var transport = new FakeTransport().ReplyJson(AskFixtures.CancelSuccess);
        var response = await Subject.Client(transport).AskCancel.PostAsync();
        Assert.Equal("/ask/cancel", transport.LastTarget);
        Assert.Equal("POST", transport.Last.Method.Method);
        Assert.Equal("Pergunta cancelada com sucesso", response.Message);
    }

    [Fact]
    public async Task RefusesAQuestionTypeThatIsNotDefinedWithoutSending()
    {
        var transport = new FakeTransport();
        var question = new AskQuestion { Type = (QuestionType)99 };
        await Assert.ThrowsAsync<TefIPValidationException>(() => Subject.Client(transport).Ask.PostAsync(new AskRequest(question)));
        Assert.Empty(transport.Requests);
    }
}
