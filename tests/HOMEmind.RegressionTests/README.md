# Regression checks

Run from the project folder:

```powershell
dotnet run --project tests/HOMEmind.RegressionTests/HOMEmind.RegressionTests.csproj
```

The default checks exercise the login controller with failed Identity results, quote parsing and null handling, structured numeric validation, shared device form validation, and PayPal result parsing with a fake HTTP transport. They do not start the application or use its database/SMTP/Ollama/real PayPal.

Optional SQL tests require HOMEMIND_TEST_SQL pointing at a dedicated SQL Server test instance. The fixture overrides the supplied database name with a random HOMEmind_AuditTests_... name, creates its own schema using EnsureCreated, and drops only that newly created database. It tests invoice ownership, an unbound order token, cash exclusion, a simulated post-capture save failure, concurrent retries and single payment/capture persistence. No real payment provider is contacted. Do not use a production instance for tests.

These tests were added but could not be compiled or executed in the editing environment because .NET SDK was unavailable. The SQL fixture does not verify historical migrations; apply the migration separately on a copy of the existing database before rollout.
