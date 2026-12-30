# RopeParison

https://ropeparison.azurewebsites.net/  
  
A project to gather a database of all climbing ropes and display the data in a user friendly way for climbers to look at when considering getting a new rope.  
  
Secondary objectives:  
Present user friendly information about what the tests in the 'standards' actually look like.  
Examine the rope data to identify any interesting correlations and/or dispell misconceptions climbers have about rope properties.  
Look into using the data from triple rated ropes to create a spring-damper model of a rope.  
Expand to include static ropes and cords.
  
Stack:  
ASP.NET Core Blazor Server  
Entity Framework Core  
SQL Server  
Syncfusion Blazor (thanks to Syncfusion for their community licence)  
Angular for the [default, mobile-first site](RopeParison.Mobile/README.md)  

## Development

The solution targets .NET 10. See [upgrade and local setup notes](reviews/DOTNET10_UPGRADE.md) and [regression test instructions](RopeParison.Tests/README.md). The original failing cases are fixed. See [defect fixes and remaining work](reviews/DEFECT_FIXES.md). SQL Server integration tests are opt-in; test instructions describe the isolated database setup.

## Major update status

Start with [the current handover](HANDOVER.md) for branch checkpoints, local setup, completed work and the next stage. [The architecture review](MAJOR_UPDATE_REVIEW.md) preserves the original findings and links to implementation evidence.

The [December release](deployment/PRODUCTION_RELEASE_20261229.md) runs on .NET 10 with shareable comparisons, SQL-computed measurements and the v1 HTTP API. GitHub Actions builds and tests PRs. Production deployment requires a separate opt-in and environment review. See [release and recovery instructions](deployment/README.md).

Dependency and code cleanup is complete locally. Database and performance work comes next. Individual moderator accounts and durable history follow.
