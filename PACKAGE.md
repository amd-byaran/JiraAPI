# JiraAPI NuGet Package

Version: 1.0.0
Author: AMD
Description: C# client library for Jira REST API operations

## Features

- Issue management (create, update, find)
- Epic and Story operations
- Custom field handling
- Project version management
- Component management
- Mock mode for testing
- Async/await support

## Usage

```csharp
using JiraAPI;

var jira = new JiraApi("https://your-jira.atlassian.net", "username", "token");
await jira.SetupProject("PROJECT_KEY");
var issues = await jira.FindTicket("PROJECT_KEY", "search term");
```

## Dependencies

- .NET 8.0
- System.Text.Json 8.0.0