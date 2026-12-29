# RopeParison mobile UI

An Angular 21 app for browsing and comparing ropes on a phone. ASP.NET Core serves the build at `/m/`, next to the Blazor site. See [the design notes and evidence](../reviews/MOBILE_UI.md).

Use Node 22.12 or later, or 24. From this folder:

```powershell
npm ci
npm test
npm run build   # writes to ../RopeParison/wwwroot/m, which Git ignores
```

Build this before the .NET solution. `dotnet publish` stops with an error when the build is missing.

For live reload, run the site on port 5169 with the local database, then run `npm start` and open http://localhost:4200/m/. API calls are passed to port 5169.

The app imports the generated client from `api/v1/client`. Don't copy or edit those files here.
