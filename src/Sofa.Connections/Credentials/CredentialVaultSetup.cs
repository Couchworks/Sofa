namespace Sofa.Connections.Credentials;

public static class CredentialVaultSetup
{
    public static IServiceCollection AddCredentialVault(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<KeyEncryptionKeyOptions>()
            .Bind(configuration.GetSection(KeyEncryptionKeyOptions.Section))
            .Validate(
                options => options.KeyEncryptionKey.Length >= KeyEncryptionKeyOptions.MinimumSecretLength,
                $"{KeyEncryptionKeyOptions.Section}:{nameof(KeyEncryptionKeyOptions.KeyEncryptionKey)} must be a secret " +
                $"of at least {KeyEncryptionKeyOptions.MinimumSecretLength} characters.")
            .ValidateOnStart();
        services.AddSingleton<IKeyEncryptionKeys, ConfiguredKeyEncryptionKeys>();
        services.AddSingleton<ICredentialVault, EnvelopeEncryption>();
        return services;
    }
}
