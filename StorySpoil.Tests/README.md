# Story Spoil API tests

Run the entire NUnit fixture with the .NET 10 SDK. Use a dedicated Story Spoil
account. The exam API uses plain HTTP, so use a password unique to this service.

## Local run in PowerShell

Open a new PowerShell window in the folder containing `StorySpoil.slnx`.
When prompted, enter the Story Spoil username and password. The sign-in request
obtains a fresh JWT. No token needs to be copied from Swagger.

```powershell
$storyLogin = Get-Credential -Message 'Story Spoil test account'
if ($null -eq $storyLogin) { throw 'Sign-in cancelled.' }
try {
    $env:STORY_USERNAME = $storyLogin.UserName
    $env:STORY_PASSWORD = $storyLogin.GetNetworkCredential().Password
    dotnet test .\StorySpoil.slnx --configuration Release
}
finally {
    Remove-Item Env:STORY_USERNAME, Env:STORY_PASSWORD -ErrorAction SilentlyContinue
    Remove-Variable storyLogin
}
```

If both environment variables are already set, simply run
`dotnet test StorySpoil.slnx --configuration Release`.

## GitHub Actions

Create repository secrets named `STORY_USERNAME` and `STORY_PASSWORD` under
**Settings → Secrets and variables → Actions**. A push to `main` runs the workflow.
The same workflow can also be started manually from the Actions tab.

## Expected results

All seven tests should pass. The first four tests create a story, edit it by the
returned ID, retrieve the stories and delete the test story. The remaining tests
check an incomplete POST (400), an unknown ID on PUT (404) and an unknown ID
on DELETE (400). Running the edit or delete test alone skips the step that supplies
the story ID.
