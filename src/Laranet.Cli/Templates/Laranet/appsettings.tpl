{
  "Application": {
    "Name": "{{RootNamespace}}",
    "Version": "1.0.0"
  },

  "ConnectionStrings": {
    "DefaultConnection": "{{DefaultConnectionString}}"
  },

  "Database": {
    "ApplyMigrationsOnStartup": false,
    "SeedOnStartup": false
  },

  "Seed": {
    "AdminEmail": "admin@localhost"
  },

  "Auth": {
    "Issuer": "{{RootNamespace}}",
    "Audience": "{{RootNamespace}}.Client",
    "AccessTokenMinutes": 15,
    "RefreshTokenDays": 7,
    "RegistrationEnabled": true
  },

  "RateLimit": {
    "PermitLimit": 100,
    "AuthPermitLimit": 10,
    "WindowSeconds": 60
  },

  "Cors": {
    "AllowedOrigins": []
  },

  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },

  "AllowedHosts": "*"
}
