using System;
using System.Text.Json.Nodes;
using JiraAPI;

/// <summary>
/// Example demonstrating how to use the overloaded CreatePayload method with ADF (Atlassian Document Format)
/// </summary>
public class ADFExample
{
    public static void DemonstrateADFUsage()
    {
        // Example 1: Simple ADF paragraph
        var simpleAdfDescription = new JsonObject
        {
            ["version"] = 1,
            ["type"] = "doc",
            ["content"] = new JsonArray
            {
                new JsonObject
                {
                    ["type"] = "paragraph",
                    ["content"] = new JsonArray
                    {
                        new JsonObject
                        {
                            ["type"] = "text",
                            ["text"] = "This is a simple ADF description with some "
                        },
                        new JsonObject
                        {
                            ["type"] = "text",
                            ["text"] = "bold text",
                            ["marks"] = new JsonArray
                            {
                                new JsonObject { ["type"] = "strong" }
                            }
                        },
                        new JsonObject
                        {
                            ["type"] = "text",
                            ["text"] = " and some "
                        },
                        new JsonObject
                        {
                            ["type"] = "text",
                            ["text"] = "italic text",
                            ["marks"] = new JsonArray
                            {
                                new JsonObject { ["type"] = "em" }
                            }
                        },
                        new JsonObject
                        {
                            ["type"] = "text",
                            ["text"] = "."
                        }
                    }
                }
            }
        };

        // Example 2: ADF with code block
        var codeBlockAdfDescription = new JsonObject
        {
            ["version"] = 1,
            ["type"] = "doc",
            ["content"] = new JsonArray
            {
                new JsonObject
                {
                    ["type"] = "paragraph",
                    ["content"] = new JsonArray
                    {
                        new JsonObject
                        {
                            ["type"] = "text",
                            ["text"] = "Here's some code to reproduce the issue:"
                        }
                    }
                },
                new JsonObject
                {
                    ["type"] = "codeBlock",
                    ["attrs"] = new JsonObject
                    {
                        ["language"] = "csharp"
                    },
                    ["content"] = new JsonArray
                    {
                        new JsonObject
                        {
                            ["type"] = "text",
                            ["text"] = "var api = new JiraApi(serverUrl, username, password);\nvar payload = await api.CreatePayload(projectKey, epic, summary, adfDescription, \"Bug\");\nvar result = await api.CreateOrUpdateTicket(payload);"
                        }
                    }
                }
            }
        };

        // Example 3: ADF with bullet list
        var bulletListAdfDescription = new JsonObject
        {
            ["version"] = 1,
            ["type"] = "doc",
            ["content"] = new JsonArray
            {
                new JsonObject
                {
                    ["type"] = "paragraph",
                    ["content"] = new JsonArray
                    {
                        new JsonObject
                        {
                            ["type"] = "text",
                            ["text"] = "Steps to reproduce:"
                        }
                    }
                },
                new JsonObject
                {
                    ["type"] = "bulletList",
                    ["content"] = new JsonArray
                    {
                        new JsonObject
                        {
                            ["type"] = "listItem",
                            ["content"] = new JsonArray
                            {
                                new JsonObject
                                {
                                    ["type"] = "paragraph",
                                    ["content"] = new JsonArray
                                    {
                                        new JsonObject
                                        {
                                            ["type"] = "text",
                                            ["text"] = "Open the application"
                                        }
                                    }
                                }
                            }
                        },
                        new JsonObject
                        {
                            ["type"] = "listItem",
                            ["content"] = new JsonArray
                            {
                                new JsonObject
                                {
                                    ["type"] = "paragraph",
                                    ["content"] = new JsonArray
                                    {
                                        new JsonObject
                                        {
                                            ["type"] = "text",
                                            ["text"] = "Navigate to the settings page"
                                        }
                                    }
                                }
                            }
                        },
                        new JsonObject
                        {
                            ["type"] = "listItem",
                            ["content"] = new JsonArray
                            {
                                new JsonObject
                                {
                                    ["type"] = "paragraph",
                                    ["content"] = new JsonArray
                                    {
                                        new JsonObject
                                        {
                                            ["type"] = "text",
                                            ["text"] = "Click the problematic button"
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        };

        Console.WriteLine("ADF Examples created successfully!");
        Console.WriteLine("Use these JsonNode objects with the overloaded CreatePayload method:");
        Console.WriteLine();
        Console.WriteLine("// Usage example:");
        Console.WriteLine("var api = new JiraApi(serverUrl, username, password);");
        Console.WriteLine("var payload = await api.CreatePayload(");
        Console.WriteLine("    projectKey: \"PROJ\",");
        Console.WriteLine("    epicLink: \"PROJ-123\",");
        Console.WriteLine("    summary: \"Bug with rich text description\",");
        Console.WriteLine("    descriptionAdf: simpleAdfDescription, // <-- Pass JsonNode directly");
        Console.WriteLine("    issueType: \"Bug\");");
        Console.WriteLine("var result = await api.CreateOrUpdateTicket(payload);");
    }
}