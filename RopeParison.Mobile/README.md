# RopeParison mobile-first UI

An Angular 21 app for browsing, comparing, adding and correcting ropes on a phone. ASP.NET Core serves it as the default site. The Blazor site is linked as the classic site. See [the design notes and evidence](../reviews/MOBILE_UI.md).

Use Node 22.12 or later, or 24. From this folder:

```powershell
npm ci
npm test
npm run build   # writes to ../RopeParison/wwwroot/app, which Git ignores
```

Build this before the .NET solution. `dotnet publish` stops with an error when the build is missing.

For live reload, run the site on port 5169 with the local database, then run `npm start` and open http://localhost:4200. API calls are passed to port 5169. Links to the classic site only work on the real host.

The app imports the generated client from `api/v1/client`. Don't copy or edit those files here.
