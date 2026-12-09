namespace TefIP.Testing.Fixtures;

public static class DeviceFixtures
{
    public const string Status = """{"status":"running","uptimeSeconds":1,"startedAt":"2026-01-01T00:00:00Z"}""";

    public const string Info = """
        {"appName":"TEF IP","version":"1.0.0","build":"23","platform":"android","locale":"pt_BR",
        "timeZone":"America/Sao_Paulo","mode":"production","isActive":true,"isBusy":false}
        """;

    public const string Success = """{"message":"ok"}""";

    public const string ConflictError = """{"code":409,"message":"Já existe uma venda ativa!"}""";

    public const string ConflictMessage = "Já existe uma venda ativa!";

    public const string RefusedError = """{"message":"recusado"}""";

    public const string BusyError = """{"code":503,"message":"Aplicativo ocupado realizando outra operação, tente mais tarde!"}""";

    public const string Username = "user";

    public const string Password = "secret-çã";

    public const string EncodedCredentials = "dXNlcjpzZWNyZXQtw6fDow==";
}
