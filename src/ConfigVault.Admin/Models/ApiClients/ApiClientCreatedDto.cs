namespace ConfigVault.Admin.Models.ApiClients;

public sealed record ApiClientCreatedDto(ApiClientDto Client, string? ClientSecret);
