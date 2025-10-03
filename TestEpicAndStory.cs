using System;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using JiraAPI;

namespace JiraAPI.TestApp
{
    class Program
    {
        static async Task Main(string[] args)
        {
            // Configuration
            string serverUrl = "https://ontrack-internal.amd.com/";
            string projectKey = "DEDCN6VRF";
            string epicName = "DCN Fucntional Coverage dcn5_1";
            string storyName = "DCN Functional Coverage dcn5_1 dcn_core_verif_plan";

            Console.WriteLine("=== Jira API Test ===");

            // Check if mocking mode is requested via command line argument
            bool mockingMode = args.Length > 0 && args[0].ToLower() == "mock";
            
            JiraApi jiraApi;

            if (mockingMode)
            {
                Console.WriteLine("Running in MOCKING mode - no actual API calls will be made");
                jiraApi = new JiraApi(serverUrl, "mock-user", "mock-password", true);
            }
            else
            {
                // Choose authentication method
                Console.WriteLine("Select authentication method:");
                Console.WriteLine("1. Basic Auth (Username/Password)");
                Console.WriteLine("2. Bearer Token (PAT/SSO Token)");
                Console.Write("Enter choice (1 or 2): ");
                string authChoice = Console.ReadLine();

                if (authChoice == "2")
                {
                    // Bearer Token authentication
                    Console.Write("\nEnter Bearer Token (PAT): ");
                    string token = ReadPassword();
                    Console.WriteLine();

                    // Create HttpClient with Bearer token
                    var httpClient = new System.Net.Http.HttpClient();
                    httpClient.DefaultRequestHeaders.Authorization = 
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                    
                    jiraApi = new JiraApi(serverUrl, null, null, false, httpClient);
                    Console.WriteLine($"Using Bearer Token authentication");
                }
                else
                {
                    // Basic Auth (username/password)
                    Console.Write("\nEnter Jira username: ");
                    string username = Console.ReadLine();
                    
                    Console.Write("Enter Jira password: ");
                    string password = ReadPassword();
                    Console.WriteLine();

                    jiraApi = new JiraApi(serverUrl, username, password);
                }
            }
            
            // Ask if user wants to skip ticket creation
            Console.WriteLine("\nDo you want to skip ticket creation (Step 3 & 4)?");
            Console.WriteLine("1. Run full test (Epic + Story + Custom Ticket + Linking + Users)");
            Console.WriteLine("2. Skip ticket creation (Epic + Story + Users only)");
            Console.Write("Enter choice (1 or 2) [default: 1]: ");
            string skipChoice = Console.ReadLine() ?? "1";
            bool skipTicketCreation = skipChoice == "2";

            try
            {
                Console.WriteLine($"\n=== Testing Epic and Story Creation ===");
                Console.WriteLine($"Server: {serverUrl}");
                Console.WriteLine($"Project: {projectKey}");
                Console.WriteLine($"Epic: {epicName}");
                Console.WriteLine($"Story: {storyName}");
                if (skipTicketCreation)
                {
                    Console.WriteLine("Mode: Skipping ticket creation and linking");
                }
                Console.WriteLine();

                // Step 1: Get or Create Epic
                Console.WriteLine("Step 1: Getting or creating Epic...");
                JsonNode epic = await jiraApi.GetOrCreateEpic(projectKey, epicName);
                
                if (epic == null)
                {
                    Console.WriteLine("✗ Failed to get or create Epic");
                    return;
                }

                string epicKey = jiraApi.GetIssueKey(epic);
                string epicLink = jiraApi.IssueKeyToLink(epicKey);
                
                Console.WriteLine($"✓ Epic Key: {epicKey}");
                Console.WriteLine($"✓ Epic Link: {epicLink}\n");

                // Step 2: Get or Create Story linked to the Epic
                Console.WriteLine("Step 2: Getting or creating Story...");
                JsonNode story = await jiraApi.GetOrCreateStory(
                    projectKey, 
                    storyName, 
                    storyName, 
                    epicKey
                );
                
                if (story == null)
                {
                    Console.WriteLine("✗ Failed to get or create Story");
                    return;
                }

                string storyKey = jiraApi.GetIssueKey(story);
                string storyLink = jiraApi.IssueKeyToLink(storyKey);
                
                Console.WriteLine($"✓ Story Key: {storyKey}");
                Console.WriteLine($"✓ Story Link: {storyLink}\n");

                JsonNode? customTicket = null;

                if (!skipTicketCreation)
                {
                    // Step 3: Create a custom ticket using CreatePayload and CreateOrUpdateTicket
                    Console.WriteLine("Step 3: Creating a custom ticket using CreatePayload...");
                    Console.WriteLine("Please provide the following information:\n");

                    Console.Write("Ticket Summary: ");
                    string ticketSummary = Console.ReadLine() ?? "Test Ticket";

                    Console.Write("Ticket Description (press Enter to use summary): ");
                    string ticketDescription = Console.ReadLine() ?? "";
                    if (string.IsNullOrWhiteSpace(ticketDescription))
                        ticketDescription = ticketSummary;

                    Console.Write("Issue Type (e.g., Task, Bug, Story) [default: Task]: ");
                    string issueType = Console.ReadLine() ?? "";
                    if (string.IsNullOrWhiteSpace(issueType))
                        issueType = "Task";

                    Console.Write("Link to Epic (press Enter to use previous epic key) [default: " + epicKey + "]: ");
                    string ticketEpicLink = Console.ReadLine() ?? "";
                    if (string.IsNullOrWhiteSpace(ticketEpicLink))
                        ticketEpicLink = epicKey;

                    Console.Write("Label (optional, press Enter to skip): ");
                    string? label = Console.ReadLine();

                    Console.Write("Assignee username (optional, press Enter to skip): ");
                    string? assignee = Console.ReadLine();

                    Console.Write("Reporter username (optional, press Enter to skip): ");
                    string? reporter = Console.ReadLine();

                    Console.Write("Milestone/Version (optional, press Enter to skip): ");
                    string? milestone = Console.ReadLine();

                    Console.Write("Due Date (YYYY-MM-DD format, optional, press Enter to skip): ");
                    string? dueDate = Console.ReadLine();

                    // Create labels list with "label0" and "label1"
                    var ticketLabels = new List<string> { "label0", "label1" };
                    Console.WriteLine($"Adding labels: [{string.Join(", ", ticketLabels)}]");

                    Console.WriteLine("\n--- Creating payload ---");
                    JsonObject payload = await jiraApi.CreatePayload(
                        projectKey,
                        ticketEpicLink,
                        ticketSummary,
                        ticketDescription,
                        issueType,
                        JiraTextFormat.PlainText,
                        ticketLabels,
                        components: null,
                        reporter: string.IsNullOrWhiteSpace(reporter) ? null : reporter,
                        assignee: string.IsNullOrWhiteSpace(assignee) ? null : assignee,
                        milestoneString: string.IsNullOrWhiteSpace(milestone) ? null : milestone,
                        parentKey: null,
                        dueDate: string.IsNullOrWhiteSpace(dueDate) ? null : dueDate
                    );

                    Console.WriteLine("Payload created. Creating/updating ticket...");
                    customTicket = await jiraApi.CreateOrUpdateTicket(payload);

                    if (customTicket == null)
                    {
                        Console.WriteLine("✗ Failed to create custom ticket");
                    }
                    else
                    {
                        string customTicketKey = jiraApi.GetIssueKey(customTicket);
                        string customTicketLink = jiraApi.IssueKeyToLink(customTicketKey);
                        
                        Console.WriteLine($"✓ Custom Ticket Key: {customTicketKey}");
                        Console.WriteLine($"✓ Custom Ticket Link: {customTicketLink}\n");

                        // Step 4: Link the custom ticket to the Story
                        Console.WriteLine("Step 4: Linking custom ticket to Story...");
                        bool linkResult = await jiraApi.LinkTicketToStory(customTicketKey, storyKey);
                        
                        if (linkResult)
                        {
                            Console.WriteLine($"✓ Successfully linked {customTicketKey} to {storyKey}\n");
                        }
                        else
                        {
                            Console.WriteLine($"✗ Failed to link {customTicketKey} to {storyKey}\n");
                        }
                    }
                }
                else
                {
                    Console.WriteLine("Step 3 & 4: Skipped ticket creation and linking as requested.\n");
                }

                // Step 5: Show assignable users for this project
                Console.WriteLine("Step 5: Getting assignable users for the project...");
                var assignableUsers = await jiraApi.GetAssignableUsers(projectKey);
                Console.WriteLine($"Found {assignableUsers.Count} assignable users for project {projectKey}");
                
                if (assignableUsers.Count > 0)
                {
                    Console.WriteLine("First 10 assignable users:");
                    var usersToShow = assignableUsers.Take(10).ToList();
                    for (int i = 0; i < usersToShow.Count; i++)
                    {
                        var user = usersToShow[i];
                        Console.WriteLine($"  {i + 1}. {user.name} ({user.displayName}) - {user.emailAddress}");
                    }
                }
                Console.WriteLine();

                // Demonstrate text formats (optional)
                Console.WriteLine("\nWould you like to see a demonstration of different text formats? (y/N): ");
                string showDemo = Console.ReadLine()?.ToLower();
                if (showDemo == "y" || showDemo == "yes")
                {
                    await DemonstrateTextFormats(jiraApi, projectKey, epicKey);
                }

                // Step 6: Test new ConvertLabelsToJson and CreatePayload with multiple labels
                Console.WriteLine("\nStep 6: Testing Multiple Labels Functionality...");
                
                var testLabels = new List<string> { "backend", "api", "testing", "automation" };
                string labelsJson = jiraApi.ConvertLabelsToJson(testLabels);
                Console.WriteLine($"✓ Converted labels to JSON: {labelsJson}");
                
                // Create a payload with multiple labels using List<string> directly
                var payloadWithMultipleLabels = await jiraApi.CreatePayload(
                    projectKey, 
                    epicLink, 
                    "Test Multiple Labels", 
                    "This is a test ticket demonstrating multiple labels support",
                    "Task",
                    JiraTextFormat.PlainText,
                    testLabels
                );
                
                Console.WriteLine($"✓ Created payload with multiple labels:");
                Console.WriteLine($"  Summary: {payloadWithMultipleLabels["fields"]?["summary"]}");
                Console.WriteLine($"  Labels: {payloadWithMultipleLabels["fields"]?["labels"]}");
                
                // Test with empty labels list
                var emptyLabels = new List<string>();
                string emptyLabelsJson = jiraApi.ConvertLabelsToJson(emptyLabels);
                Console.WriteLine($"✓ Empty labels JSON: {emptyLabelsJson}");
                
                // Test with null list - will return "[]"
                List<string>? nullList = null;
                string nullLabelsJson = jiraApi.ConvertLabelsToJson(nullList);
                Console.WriteLine($"✓ Null labels JSON: {nullLabelsJson}");

                // Summary
                Console.WriteLine("=== Test Results ===");
                Console.WriteLine($"Epic ID: {epicKey}");
                Console.WriteLine($"Epic URL: {epicLink}");
                Console.WriteLine($"Story ID: {storyKey}");
                Console.WriteLine($"Story URL: {storyLink}");
                if (customTicket != null)
                {
                    string customTicketKey = jiraApi.GetIssueKey(customTicket);
                    string customTicketLink = jiraApi.IssueKeyToLink(customTicketKey);
                    Console.WriteLine($"Custom Ticket ID: {customTicketKey}");
                    Console.WriteLine($"Custom Ticket URL: {customTicketLink}");
                }
                else if (skipTicketCreation)
                {
                    Console.WriteLine("Custom Ticket: Skipped as requested");
                }
                Console.WriteLine("\n✓ Test completed successfully!");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n✗ Error: {ex.Message}");
                Console.WriteLine($"Stack Trace: {ex.StackTrace}");
            }
            finally
            {
                // Cleanup
                jiraApi.Dispose();
            }

            Console.WriteLine("\nPress any key to exit...");
            Console.ReadKey();
        }

        /// <summary>
        /// Demonstrates the different text format options for CreatePayload
        /// </summary>
        private static async Task DemonstrateTextFormats(JiraApi jiraApi, string projectKey, string epicKey)
        {
            Console.WriteLine("\n=== Text Format Demonstration ===");
            
            // Example 1: Plain Text (explicit format specification)
            Console.WriteLine("1. Plain Text Format:");
            var plainTextPayload = await jiraApi.CreatePayload(
                projectKey, epicKey, 
                "Test Plain Text", 
                "This is a simple plain text description with no formatting.",
                "Bug",
                JiraTextFormat.PlainText
            );
            Console.WriteLine("   ✓ Created payload with plain text description");
            
            // Example 2: Jira Wiki Markup
            Console.WriteLine("\n2. Jira Wiki Markup Format:");
            string wikiMarkup = @"h2. Test Summary
This is a *bold* text and _italic_ text.

h3. Steps to Reproduce:
# First step
# Second step
# Third step

h3. Expected vs Actual:
||Expected||Actual||
|Working correctly|Shows error|
|Data saves|Data lost|

[Link to documentation|https://example.com]";
            
            var wikiPayload = await jiraApi.CreatePayload(
                projectKey, epicKey,
                "Test Wiki Markup",
                wikiMarkup,
                "Bug",
                JiraTextFormat.JiraWiki
            );
            Console.WriteLine("   ✓ Created payload with Jira Wiki markup");
            
            // Example 3: ADF (Atlassian Document Format) via TextToJiraJson
            Console.WriteLine("\n3. ADF Format (auto-converted from text with tables):");
            string textWithTable = @"Test Results Summary

The following issues were found during testing:

|Issue Type|Count|Priority|
|Bugs|5|High|
|Improvements|3|Medium|
|Tasks|2|Low|

Please review the findings at https://example.com/report";
            
            var adfPayload = await jiraApi.CreatePayload(
                projectKey, epicKey,
                "Test ADF Format",
                textWithTable,
                "Bug",
                JiraTextFormat.ADF
            );
            Console.WriteLine("   ✓ Created payload with ADF format (auto-converted from text with tables)");
            
            // Example 4: Raw ADF JSON (advanced usage)
            Console.WriteLine("\n4. Raw ADF JSON Format:");
            string rawAdfJson = @"{
                ""type"": ""doc"",
                ""version"": 1,
                ""content"": [
                    {
                        ""type"": ""paragraph"",
                        ""content"": [
                            {
                                ""type"": ""text"",
                                ""text"": ""This is a paragraph with "",
                                ""marks"": []
                            },
                            {
                                ""type"": ""text"",
                                ""text"": ""bold text"",
                                ""marks"": [{""type"": ""strong""}]
                            },
                            {
                                ""type"": ""text"",
                                ""text"": "" and a link: ""
                            },
                            {
                                ""type"": ""text"",
                                ""text"": ""Example Link"",
                                ""marks"": [{""type"": ""link"", ""attrs"": {""href"": ""https://example.com""}}]
                            }
                        ]
                    }
                ]
            }";
            
            var rawAdfPayload = await jiraApi.CreatePayload(
                projectKey, epicKey,
                "Test Raw ADF JSON",
                rawAdfJson,
                "Bug",
                JiraTextFormat.ADF
            );
            Console.WriteLine("   ✓ Created payload with raw ADF JSON");
            
            Console.WriteLine("\n=== Format Comparison Complete ===");
            Console.WriteLine("All four text format methods are now available:");
            Console.WriteLine("- CreatePayload() with JiraTextFormat parameter");
            Console.WriteLine("- CreatePayload() (default plain text for backward compatibility)");
            Console.WriteLine("- CreatePayload() with JiraTextFormat.ADF");
            Console.WriteLine("- CreatePayload() with JiraTextFormat.JiraWiki");
        }

        /// <summary>
        /// Reads password from console input while masking the characters
        /// </summary>
        private static string ReadPassword()
        {
            string password = "";
            ConsoleKeyInfo key;

            do
            {
                key = Console.ReadKey(true);

                // Backspace handling
                if (key.Key == ConsoleKey.Backspace && password.Length > 0)
                {
                    password = password.Substring(0, password.Length - 1);
                    Console.Write("\b \b");
                }
                // Normal character input
                else if (!char.IsControl(key.KeyChar))
                {
                    password += key.KeyChar;
                    Console.Write("*");
                }
            } while (key.Key != ConsoleKey.Enter);

            return password;
        }
    }
}
