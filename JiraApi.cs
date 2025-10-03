using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace JiraAPI
{
    public enum JiraTextFormat
    {
        PlainText,
        ADF,
        JiraWiki
    }
    
    public class JiraApi
    {
        private HttpClient _httpClient;
        private string _serverUrl;
        private string _username;
        private string _password;
        private bool _mockingModeEnable;
        private JsonNode[] _versions;
        private JsonNode[] _componentFields;

        public JiraApi(string serverUrl = null, string user = null, string password = null, bool mockingModeEnable = false, HttpClient httpClient = null)
        {
            _mockingModeEnable = mockingModeEnable;
            
            if (_mockingModeEnable)
            {
                Console.WriteLine("Enabled Mock Mode");
            }

            Login(serverUrl, user, password, httpClient);
            _versions = null;
            _componentFields = null;
        }

        public void Login(string serverUrl, string username, string password, HttpClient httpClient = null)
        {
            // Remove trailing slash from server URL to avoid double slashes in API calls
            _serverUrl = serverUrl?.TrimEnd('/');
            _username = username;
            _password = password;

            if (httpClient != null)
            {
                // Use the provided pre-authenticated HttpClient
                _httpClient = httpClient;
                Console.WriteLine("Using provided HttpClient for authentication");
            }
            else
            {
                // Create new HttpClient and authenticate it
                _httpClient = new HttpClient();
                if (!string.IsNullOrEmpty(_password))
                {
                    var credentials = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{_username}:{_password}"));
                    _httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", credentials);
                    Console.WriteLine($"Authentication configured for user: {_username}");
                    Console.WriteLine($"Server URL: {_serverUrl}");
                }
                else
                {
                    Console.WriteLine("Warning: No password provided for authentication");
                }
            }
        }

        public async Task SetupProject(string projectKey)
        {
            if (_versions == null)
            {
                _versions = await GetVersionIds(projectKey);
            }
            if (_componentFields == null)
            {
                _componentFields = await GetAllFieldValues(projectKey, "Component/s");
            }
        }

        public string IssueKeyToLink(string issueKey)
        {
            return $"{_serverUrl}/browse/{issueKey}";
        }

        public async Task<JsonNode[]> FindTicket(string projectKey, string summaryString, string issuetype = null)
        {
            var jqlQuery = $"project = {projectKey} AND summary ~ \"{summaryString}\"";
            
            if (!string.IsNullOrEmpty(issuetype))
            {
                jqlQuery = $"project = {projectKey} AND summary ~ \"{summaryString}\" AND issuetype = \"{issuetype}\"";
            }

            var queryParams = $"jql={Uri.EscapeDataString(jqlQuery)}&fields=key";
            var url = $"{_serverUrl}/rest/api/2/search?{queryParams}";

            Console.WriteLine($"JQL Query: {jqlQuery}");

            var response = await _httpClient.GetAsync(url);
            
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var data = JsonNode.Parse(content);
                var issues = data["issues"]?.AsArray();
                
                return issues?.Count > 0 ? issues.ToArray() : null;
            }
            else
            {
                response.EnsureSuccessStatusCode();
                return null;
            }
        }

        public async Task<JsonNode> FindEpic(string projectKey, string epicString)
        {
            var jqlQuery = $"project = {projectKey} AND summary ~ \"{epicString}\" AND issuetype = Epic";
            var queryParams = $"jql={Uri.EscapeDataString(jqlQuery)}&fields=key";
            var url = $"{_serverUrl}/rest/api/2/search?{queryParams}";

            Console.WriteLine($"Calling Jira API: {url}");
            var response = await _httpClient.GetAsync(url);
            Console.WriteLine($"Response Status: {response.StatusCode}");
            
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var data = JsonNode.Parse(content);
                var issues = data["issues"]?.AsArray();
                
                return issues?.Count > 0 ? issues[0] : null;
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                // 404 is valid - it means no results found
                return null;
            }
            else
            {
                var responseBody = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"Error Response Body: {responseBody}");
                response.EnsureSuccessStatusCode();
                return null;
            }
        }

        public async Task<JsonNode[]> GetAllFields()
        {
            var url = $"{_serverUrl}/rest/api/2/field";
            var response = await _httpClient.GetAsync(url);
            
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                return JsonNode.Parse(content).AsArray().ToArray();
            }
            
            response.EnsureSuccessStatusCode();
            return null;
        }

        public async Task<JsonNode> GetIssueTypesAndFields(string projectKey)
        {
            var url = $"{_serverUrl}/rest/api/2/issue/createmeta?projectKeys={projectKey}&expand=projects.issuetypes.fields";
            var response = await _httpClient.GetAsync(url);
            
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                return JsonNode.Parse(content);
            }
            
            response.EnsureSuccessStatusCode();
            return null;
        }

        public async Task<JsonNode> GetFieldsForIssue(string issueId)
        {
            var url = $"{_serverUrl}/rest/api/2/issue/{issueId}/editmeta";
            var response = await _httpClient.GetAsync(url);
            
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                return JsonNode.Parse(content);
            }
            
            response.EnsureSuccessStatusCode();
            return null;
        }

        public async Task<string> FindCustomFieldId(string fieldName)
        {
            var url = $"{_serverUrl}/rest/api/2/field";
            var response = await _httpClient.GetAsync(url);
            
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var fields = JsonNode.Parse(content).AsArray();
                foreach (var field in fields)
                {
                    if (string.Equals(fieldName, field["name"]?.ToString(), StringComparison.OrdinalIgnoreCase))
                    {
                        //Console.WriteLine($"Found {fieldName}: {field["id"]?.ToString()}");
                        return field["id"]?.ToString();
                    }
                }
                
                throw new ArgumentException($"Field '{fieldName}' not found");
            }
            else
            {
                var responseText = await response.Content.ReadAsStringAsync();
                throw new HttpRequestException($"Failed to fetch fields: {response.StatusCode} - {responseText}");
            }
        }

        public async Task<JsonNode[]> GetFieldValidValues(string fieldId)
        {
            var url = $"{_serverUrl}/rest/api/3/field/{fieldId}/option";
            var response = await _httpClient.GetAsync(url);
            
            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException($"Failed to fetch field values: {response.StatusCode} {await response.Content.ReadAsStringAsync()}");
            }
            
            var content = await response.Content.ReadAsStringAsync();
            var data = JsonNode.Parse(content);
            var values = data["values"]?.AsArray();
            
            return values?.ToArray() ?? new JsonNode[0];
        }

        public async Task<bool> IsValueInField(string fieldId, string valueToCheck)
        {
            var validValues = await GetFieldValidValues(fieldId);
            
            return validValues.Any(value => 
                string.Equals(value["value"]?.ToString(), valueToCheck, StringComparison.OrdinalIgnoreCase));
        }

        public string GetIssueKey(JsonNode issue)
        {
            return issue["key"]?.ToString();
        }

        public string GetIssueName(JsonNode issue)
        {
            return issue["name"]?.ToString();
        }

        public async Task<JsonNode[]> GetVersionIds(string projectKey)
        {
            Console.WriteLine("retrieved all milestone ids");
            var url = $"{_serverUrl}/rest/api/2/project/{projectKey}/versions";
            var response = await _httpClient.GetAsync(url);

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                _versions = JsonNode.Parse(content).AsArray().ToArray();

                // Console.WriteLine("milestone values:");
                // foreach (var version in _versions)
                // {
                //     var versionName = version["name"]?.ToString();
                //     Console.WriteLine(versionName);
                // }
                return _versions;
            }
            else
            {
                Console.WriteLine($"Failed to retrieve versions. Status code: {response.StatusCode}");
                return null;
            }
        }

        public string FindVersionIdByNamed(string versionName)
        {
            if (_versions != null)
            {
                foreach (var version in _versions)
                {
                    if (string.Equals(version["name"]?.ToString(), versionName, StringComparison.OrdinalIgnoreCase))
                    {
                        return version["id"]?.ToString();
                    }
                }
            }
            return null;
        }

        public async Task<JsonNode[]> GetAllFieldValues(string projectKey, string fieldName)
        {
            var fieldId = await FindCustomFieldId(fieldName);
            Console.WriteLine($"{fieldName} values:");

            if (string.IsNullOrEmpty(fieldId))
            {
                Console.WriteLine($"field_id not found for field name {fieldName}");
                return null;
            }

            var url = $"{_serverUrl}/rest/api/2/project/{projectKey}/{fieldId}";
            var response = await _httpClient.GetAsync(url);

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var fieldValues = JsonNode.Parse(content).AsArray().ToArray();

                // foreach (var component in fieldValues)
                // {
                //     Console.WriteLine($"ID: {component["id"]}, Name: {component["name"]}");
                // }
                return fieldValues;
            }
            else
            {
                Console.WriteLine($"Failed to get field values. Status code: {response.StatusCode}, Response: {await response.Content.ReadAsStringAsync()}");
                return null;
            }
        }

        public async Task<List<(string name, string displayName, string emailAddress)>> GetAssignableUsers(string projectKey)
        {
            var url = $"{_serverUrl}/rest/api/2/user/assignable/search?project={projectKey}&maxResults=1000";
            var response = await _httpClient.GetAsync(url);

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var users = JsonNode.Parse(content).AsArray();
                var userList = new List<(string name, string displayName, string emailAddress)>();

                Console.WriteLine("Assignable users:");
                foreach (var user in users)
                {
                    var username = user["name"]?.ToString();
                    var displayName = user["displayName"]?.ToString();
                    var emailAddress = user["emailAddress"]?.ToString();
                    
                    if (!string.IsNullOrEmpty(username))
                    {
                        userList.Add((username, displayName ?? "", emailAddress ?? ""));
                        //Console.WriteLine($"Username: {username}, Display Name: {displayName}, Email: {emailAddress}");
                    }
                }

                return userList;
            }
            else
            {
                var responseText = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"Failed to get assignable users. Status code: {response.StatusCode}, Response: {responseText}");
                return new List<(string name, string displayName, string emailAddress)>();
            }
        }

        public string[] FindComponentsIdByNamed(string[] componentNames)
        {
            var ids = new List<string>();
            if (_componentFields != null)
            {
                foreach (var compName in componentNames)
                {
                    foreach (var comp in _componentFields)
                    {
                        if (string.Equals(comp["name"]?.ToString(), compName, StringComparison.OrdinalIgnoreCase))
                        {
                            ids.Add(comp["id"]?.ToString());
                        }
                    }
                }
            }
            return ids.ToArray();
        }

        public string[] FindComponentLeadsNames(string[] componentNames)
        {
            var leads = new List<string>();
            if (_componentFields != null)
            {
                if (componentNames.Contains("All", StringComparer.OrdinalIgnoreCase))
                {
                    leads.AddRange(_componentFields
                        .Where(component => component["lead"] != null)
                        .Select(component => component["lead"]["name"]?.ToString())
                        .Where(name => !string.IsNullOrEmpty(name)));
                }
                else
                {
                    leads.AddRange(_componentFields
                        .Where(component => component["lead"] != null && 
                                           componentNames.Contains(component["name"]?.ToString(), StringComparer.OrdinalIgnoreCase))
                        .Select(component => component["lead"]["name"]?.ToString())
                        .Where(name => !string.IsNullOrEmpty(name)));
                }
            }
            return leads.Distinct().ToArray();
        }

        /// <summary>
        /// Converts a list of strings to a JSON array string for use with Jira labels
        /// </summary>
        /// <param name="labels">List of label strings</param>
        /// <returns>JSON array string representation of the labels</returns>
        public string ConvertLabelsToJson(List<string>? labels)
        {
            if (labels == null || labels.Count == 0)
                return "[]";

            var jsonArray = new JsonArray();
            foreach (var label in labels)
            {
                if (!string.IsNullOrWhiteSpace(label))
                {
                    jsonArray.Add(JsonValue.Create(label));
                }
            }
            return jsonArray.ToJsonString();
        }

        public async Task<JsonObject> CreatePayload(string projectKey, string epicLink, string summary, string description, string issueType, JiraTextFormat descriptionFormat = JiraTextFormat.PlainText, List<string>? labels = null, string[]? components = null, string? reporter = null, string? assignee = null, string? milestoneString = null, string? parentKey = null, string? dueDate = null, string changelist = "0")
        {
            var epicLinkCustomFieldId = await FindCustomFieldId("Epic Link");
            string milestoneId = null;

            if (_versions == null)
            {
                _versions = await GetVersionIds(projectKey);
            }
            if (_componentFields == null)
            {
                _componentFields = await GetAllFieldValues(projectKey, "Component/s");
            }

            if (!string.IsNullOrEmpty(milestoneString))
            {
                milestoneId = FindVersionIdByNamed(milestoneString);
            }
            if (string.IsNullOrEmpty(description))
            {
                description = summary;
            }

            // Process description based on format
            JsonNode descriptionField = ProcessDescriptionByFormat(description, descriptionFormat);

            var payload = new JsonObject
            {
                ["fields"] = new JsonObject
                {
                    ["project"] = new JsonObject { ["key"] = projectKey },
                    ["summary"] = summary,
                    ["description"] = descriptionField,
                    ["issuetype"] = new JsonObject { ["name"] = issueType }
                }
            };

            var fields = payload["fields"].AsObject();

            if (!string.IsNullOrEmpty(epicLink))
            {
                fields[epicLinkCustomFieldId] = epicLink;
            }
            if (!string.IsNullOrEmpty(milestoneId))
            {
                fields["fixVersions"] = JsonNode.Parse($"[{{\"id\": \"{milestoneId}\"}}]");
            }
            // Handle parent-child relationship - only Sub-task issue types can have parents
            if (!string.IsNullOrEmpty(parentKey))
            {
                // If a parent is specified but issue type is not Sub-task, automatically change to Sub-task
                if (!string.Equals(issueType, "Sub-task", StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine($"Warning: Parent specified for issue type '{issueType}'. Only Sub-task types can have parents. Changing issue type to 'Sub-task'.");
                    fields["issuetype"] = new JsonObject { ["name"] = "Sub-task" };
                }
                fields["parent"] = new JsonObject { ["key"] = parentKey };
            }
                
            if (labels != null && labels.Count > 0)
            {
                var labelsArray = new JsonArray();
                foreach (var label in labels)
                {
                    if (!string.IsNullOrWhiteSpace(label))
                    {
                        labelsArray.Add(JsonValue.Create(label));
                    }
                }
                fields["labels"] = labelsArray;
            }                
            
            if (components != null && components.Length > 0)
            {
                var ids = FindComponentsIdByNamed(components);
                if (ids != null && ids.Length > 0)
                {
                    var componentsList = new JsonArray();
                    foreach (var id in ids)
                    {
                        componentsList.Add(new JsonObject { ["id"] = id });
                    }
                    fields["components"] = componentsList;
                }
            }
            if (!string.IsNullOrEmpty(reporter))
            {
                fields["reporter"] = new JsonObject { ["name"] = reporter };
            }
            if (!string.IsNullOrEmpty(assignee))
            {
                fields["assignee"] = new JsonObject { ["name"] = assignee };
            }
            if (!string.IsNullOrEmpty(dueDate))
            {
                fields["duedate"] = dueDate;
            }

            // Mandatory fields
            fields[await FindCustomFieldId("Functional Area")] = new JsonObject { ["value"] = "N/A" };
            fields[await FindCustomFieldId("Error Type")] = new JsonObject { ["value"] = "N/A" };
            fields[await FindCustomFieldId("Revision Where-Found")] = changelist;
            fields[await FindCustomFieldId("Severity")] = new JsonObject { ["value"] = "normal" };
            fields[await FindCustomFieldId("Defect Type")] = new JsonObject { ["value"] = "Functional" };
            //fields[await FindCustomFieldId("Variant")] = JsonNode.Parse($"[{{\"value\": \"N/A\"}}]");

            return payload;
        }

        /// <summary>
        /// Overloaded version of CreatePayload that accepts JsonNode for ADF description format
        /// </summary>
        /// <param name="projectKey">The project key</param>
        /// <param name="epicLink">Epic link key</param>
        /// <param name="summary">Issue summary</param>
        /// <param name="descriptionAdf">Description as JsonNode in ADF format</param>
        /// <param name="issueType">Issue type</param>
        /// <param name="labels">List of labels</param>
        /// <param name="components">Array of component names</param>
        /// <param name="reporter">Reporter username</param>
        /// <param name="assignee">Assignee username</param>
        /// <param name="milestoneString">Milestone/version name</param>
        /// <param name="parentKey">Parent issue key (for Sub-tasks)</param>
        /// <param name="dueDate">Due date</param>
        /// <param name="changelist">Changelist number</param>
        /// <returns>JsonObject payload for Jira API</returns>
        public async Task<JsonObject> CreatePayload(string projectKey, string epicLink, string summary, JsonNode descriptionAdf, string issueType, List<string>? labels = null, string[]? components = null, string? reporter = null, string? assignee = null, string? milestoneString = null, string? parentKey = null, string? dueDate = null, string changelist = "0")
        {
            var epicLinkCustomFieldId = await FindCustomFieldId("Epic Link");
            string milestoneId = null;

            if (_versions == null)
            {
                _versions = await GetVersionIds(projectKey);
            }
            if (_componentFields == null)
            {
                _componentFields = await GetAllFieldValues(projectKey, "Component/s");
            }

            if (!string.IsNullOrEmpty(milestoneString))
            {
                milestoneId = FindVersionIdByNamed(milestoneString);
            }

            // Handle ADF description - create a deep copy to avoid parent node issues
            JsonNode descriptionField;
            if (descriptionAdf != null)
            {
                try
                {
                    // Create a deep copy of the JsonNode to avoid parent node issues
                    descriptionField = JsonNode.Parse(descriptionAdf.ToJsonString());
                }
                catch (Exception)
                {
                    // If there's any issue with the JsonNode, fall back to summary
                    descriptionField = JsonValue.Create(summary);
                }
            }
            else
            {
                // If no description provided, use summary as plain text
                descriptionField = JsonValue.Create(summary);
            }

            var payload = new JsonObject
            {
                ["fields"] = new JsonObject
                {
                    ["project"] = new JsonObject { ["key"] = projectKey },
                    ["summary"] = summary,
                    ["description"] = descriptionField,
                    ["issuetype"] = new JsonObject { ["name"] = issueType }
                }
            };

            var fields = payload["fields"].AsObject();

            if (!string.IsNullOrEmpty(epicLink))
            {
                fields[epicLinkCustomFieldId] = epicLink;
            }
            if (!string.IsNullOrEmpty(milestoneId))
            {
                fields["fixVersions"] = JsonNode.Parse($"[{{\"id\": \"{milestoneId}\"}}]");
            }
            // Handle parent-child relationship - only Sub-task issue types can have parents
            if (!string.IsNullOrEmpty(parentKey))
            {
                // If a parent is specified but issue type is not Sub-task, automatically change to Sub-task
                if (!string.Equals(issueType, "Sub-task", StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine($"Warning: Parent specified for issue type '{issueType}'. Only Sub-task types can have parents. Changing issue type to 'Sub-task'.");
                    fields["issuetype"] = new JsonObject { ["name"] = "Sub-task" };
                }
                fields["parent"] = new JsonObject { ["key"] = parentKey };
            }
                
            if (labels != null && labels.Count > 0)
            {
                var labelsArray = new JsonArray();
                foreach (var label in labels)
                {
                    if (!string.IsNullOrWhiteSpace(label))
                    {
                        labelsArray.Add(JsonValue.Create(label));
                    }
                }
                fields["labels"] = labelsArray;
            }                
            
            if (components != null && components.Length > 0)
            {
                var ids = FindComponentsIdByNamed(components);
                if (ids != null && ids.Length > 0)
                {
                    var componentsList = new JsonArray();
                    foreach (var id in ids)
                    {
                        componentsList.Add(new JsonObject { ["id"] = id });
                    }
                    fields["components"] = componentsList;
                }
            }
            if (!string.IsNullOrEmpty(reporter))
            {
                fields["reporter"] = new JsonObject { ["name"] = reporter };
            }
            if (!string.IsNullOrEmpty(assignee))
            {
                fields["assignee"] = new JsonObject { ["name"] = assignee };
            }
            if (!string.IsNullOrEmpty(dueDate))
            {
                fields["duedate"] = dueDate;
            }

            // Mandatory fields
            fields[await FindCustomFieldId("Functional Area")] = new JsonObject { ["value"] = "N/A" };
            fields[await FindCustomFieldId("Error Type")] = new JsonObject { ["value"] = "N/A" };
            fields[await FindCustomFieldId("Revision Where-Found")] = changelist;
            fields[await FindCustomFieldId("Severity")] = new JsonObject { ["value"] = "normal" };
            fields[await FindCustomFieldId("Defect Type")] = new JsonObject { ["value"] = "Functional" };
            //fields[await FindCustomFieldId("Variant")] = JsonNode.Parse($"[{{\"value\": \"N/A\"}}]");

            return payload;
        }

        private JsonNode ProcessDescriptionByFormat(string description, JiraTextFormat format)
        {
            if (string.IsNullOrEmpty(description))
                return JsonValue.Create("");

            switch (format)
            {
                case JiraTextFormat.ADF:
                    // For ADF format, parse and return as JSON object
                    try
                    {
                        if (description.TrimStart().StartsWith("{") || description.TrimStart().StartsWith("["))
                        {
                            // Parse the ADF JSON string and return as object
                            var parsedAdf = JsonNode.Parse(description);
                            return parsedAdf ?? JsonValue.Create(description);
                        }
                        else
                        {
                            // If not JSON format, treat as plain text
                            return JsonValue.Create(description);
                        }
                    }
                    catch (JsonException)
                    {
                        // If parsing fails, treat as plain text
                        return JsonValue.Create(description);
                    }

                case JiraTextFormat.JiraWiki:
                case JiraTextFormat.PlainText:
                default:
                    // For plain text and Wiki markup, return as string
                    return JsonValue.Create(description);
            }
        }

        private JsonObject ConvertFieldsToUpdateFormat(JsonObject fieldsPayload)
        {
            var updatePayload = new JsonObject();
            var updateFields = new JsonObject();

            var fields = fieldsPayload["fields"]?.AsObject();
            if (fields != null)
            {
                foreach (var field in fields)
                {
                    var fieldName = field.Key;
                    var fieldValue = field.Value;

                    // Skip project and issuetype for updates (they can't be changed)
                    if (fieldName == "project" || fieldName == "issuetype")
                        continue;

                    var fieldUpdate = new JsonArray();
                    JsonNode setValue = fieldValue;

                    // Special handling for description field - if it's an ADF JSON string, parse it
                    if (fieldName == "description" && fieldValue?.GetValueKind() == JsonValueKind.String)
                    {
                        var descriptionString = fieldValue.ToString();
                        if (!string.IsNullOrEmpty(descriptionString) && 
                            (descriptionString.TrimStart().StartsWith("{") || descriptionString.TrimStart().StartsWith("[")))
                        {
                            try
                            {
                                // Parse and create a deep copy to avoid parent node issues
                                var parsedJson = JsonNode.Parse(descriptionString);
                                setValue = JsonNode.Parse(parsedJson.ToJsonString());
                            }
                            catch (JsonException)
                            {
                                // If parsing fails, create a new string node
                                setValue = JsonValue.Create(descriptionString);
                            }
                        }
                    }
                    else if (fieldValue != null)
                    {
                        // Create a deep copy of the field value to avoid parent node issues
                        setValue = JsonNode.Parse(fieldValue.ToJsonString());
                    }

                    var setOperation = new JsonObject
                    {
                        ["set"] = setValue
                    };
                    fieldUpdate.Add(setOperation);
                    updateFields[fieldName] = fieldUpdate;
                }
            }

            updatePayload["update"] = updateFields;
            return updatePayload;
        }

        public async Task<JsonNode> CreateOrUpdateTicket(JsonObject payload)
        {
            if (_mockingModeEnable)
            {
                Console.WriteLine($"mock: created ticket with payload={payload}");
                return null;
            }

            var projectKey = payload["fields"]["project"]["key"].ToString();
            var summary = payload["fields"]["summary"].ToString();
            var ticket = await FindTicket(projectKey, summary);

            var json = payload.ToJsonString();
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            if (ticket != null && ticket.Length > 0)
            {
                if (ticket.Length > 1)
                {
                    Console.WriteLine("Multiple tickets found. cannot create or update ticket");
                    foreach (var t in ticket)
                    {
                        var tk = t["key"]?.ToString();
                        Console.WriteLine($"ticket key={tk}");
                    }
                    return null;
                }

                var ticketToUpdate = ticket[0];
                var ticketId = ticketToUpdate["key"]?.ToString();
                Console.WriteLine($"updating {ticketId}");

                // Convert fields format to update format for Jira API
                var updatePayload = ConvertFieldsToUpdateFormat(payload);
                var updateJson = updatePayload.ToJsonString();
                var updateContent = new StringContent(updateJson, Encoding.UTF8, "application/json");

                var updateUrl = $"{_serverUrl}/rest/api/2/issue/{ticketId}";
                var response = await _httpClient.PutAsync(updateUrl, updateContent);

                if (response.StatusCode == System.Net.HttpStatusCode.NoContent)
                {
                    Console.WriteLine("Ticket updated successfully.");
                    return ticketToUpdate;
                }
                else
                {
                    var responseText = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"Failed to update ticket. Status code: {response.StatusCode}, Response: {responseText}");
                    return null;
                }
            }
            else
            {
                var createUrl = $"{_serverUrl}/rest/api/2/issue";
                Console.WriteLine("creating ticket");

                var response = await _httpClient.PostAsync(createUrl, content);

                if (response.StatusCode == System.Net.HttpStatusCode.Created)
                {
                    var responseText = await response.Content.ReadAsStringAsync();
                    return JsonNode.Parse(responseText);
                }
                else
                {
                    var responseText = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"Failed to create ticket. Status code: {response.StatusCode}, Response: {responseText}");
                    return null;
                }
            }
        }

        public async Task<bool> UpdateMilestone(string ticketId, string milestone)
        {
            var createIssueUrl = $"{_serverUrl}/rest/api/2/issue/{ticketId}";
            var releaseId = FindVersionIdByNamed(milestone);
            
            if (string.IsNullOrEmpty(releaseId))
            {
                Console.WriteLine($"Release {milestone} not found");
                return false;
            }

            var payload = new JsonObject
            {
                ["update"] = new JsonObject
                {
                    ["fixVersions"] = new JsonArray(new JsonObject
                    {
                        ["set"] = new JsonArray(new JsonObject { ["id"] = releaseId })
                    })
                }
            };

            var json = payload.ToJsonString();
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PutAsync(createIssueUrl, content);

            if (response.StatusCode == System.Net.HttpStatusCode.NoContent)
            {
                Console.WriteLine($"ticket_id Release updated successfully to {milestone}.");
                return true;
            }
            else
            {
                var responseText = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"Failed to update Fix Version/s. Status code: {response.StatusCode}, Response: {responseText}");
                return false;
            }
        }

        public async Task<bool> SetBlockingIssue(string issueKey, string blockingIssueKey)
        {
            if (_mockingModeEnable)
            {
                Console.WriteLine($"mock: set_blocking_issue issue_key={issueKey} blocking_issue_key={blockingIssueKey}");
                return true;
            }

            var linkPayload = new JsonObject
            {
                ["type"] = new JsonObject { ["name"] = "Blocks" },
                ["inwardIssue"] = new JsonObject { ["key"] = blockingIssueKey },
                ["outwardIssue"] = new JsonObject { ["key"] = issueKey }
            };

            if (_mockingModeEnable)
            {
                Console.WriteLine($"payload={linkPayload}");
                return true;
            }

            var linkIssueUrl = $"{_serverUrl}/rest/api/2/issueLink";
            var json = linkPayload.ToJsonString();
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var linkResponse = await _httpClient.PostAsync(linkIssueUrl, content);

            if (linkResponse.StatusCode != System.Net.HttpStatusCode.Created)
            {
                var responseText = await linkResponse.Content.ReadAsStringAsync();
                Console.WriteLine($"Failed to set blocking issue. Status code: {linkResponse.StatusCode}, Response: {responseText}");
                return false;
            }
            return true;
        }

        public async Task<bool> LinkTicketToStory(string issueKey, string storyKey)
        {
            if (_mockingModeEnable)
            {
                Console.WriteLine($"mock: link_ticket_to_story issue_key={issueKey} story_key={storyKey}");
                return true;
            }

            var linkPayload = new JsonObject
            {
                ["type"] = new JsonObject { ["name"] = "Relates" },
                ["inwardIssue"] = new JsonObject { ["key"] = issueKey },
                ["outwardIssue"] = new JsonObject { ["key"] = storyKey }
            };

            if (_mockingModeEnable)
            {
                Console.WriteLine($"payload={linkPayload}");
                return true;
            }

            var linkIssueUrl = $"{_serverUrl}/rest/api/2/issueLink";
            var json = linkPayload.ToJsonString();
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var linkResponse = await _httpClient.PostAsync(linkIssueUrl, content);

            if (linkResponse.StatusCode != System.Net.HttpStatusCode.Created)
            {
                var responseText = await linkResponse.Content.ReadAsStringAsync();
                Console.WriteLine($"HTTP error occurred: Status Code: {linkResponse.StatusCode}, Response Body: {responseText}");
                return false;
            }

            return true;
        }

        public async Task<JsonNode> GetOrCreateStory(string projectKey, string summary, string description, string epicLink)
        {
            if (_mockingModeEnable)
            {
                Console.WriteLine($"mock: get_or_create_story project_key={projectKey} summary={summary} description={description} epic_link={epicLink}");
                return null;
            }

            var storyTicket = await FindTicket(projectKey, summary, "Story");
            if (storyTicket != null && storyTicket.Length > 1)
            {
                Console.WriteLine("Multiple tickets found. cannot create or update ticket");
                return null;
            }

            if (storyTicket != null && storyTicket.Length > 0)
            {
                return storyTicket[0];
            }

            var epicLinkCustomFieldId = await FindCustomFieldId("Epic Link");

            var payload = new JsonObject
            {
                ["fields"] = new JsonObject
                {
                    ["project"] = new JsonObject { ["key"] = projectKey },
                    ["summary"] = summary,
                    ["description"] = description,
                    ["issuetype"] = new JsonObject { ["name"] = "Story" }
                }
            };

            var fields = payload["fields"].AsObject();

            if (!string.IsNullOrEmpty(epicLink))
            {
                fields[epicLinkCustomFieldId] = epicLink;
            }

            // Mandatory fields - all commented out as this Jira instance rejects default values
            // Users will need to manually fill these fields in the Jira UI or discover valid values for their instance
            fields[await FindCustomFieldId("Functional Area")] = new JsonObject { ["value"] = "N/A" };
            fields[await FindCustomFieldId("Error Type")] = new JsonObject { ["value"] = "N/A" };
            fields[await FindCustomFieldId("Revision Where-Found")] = "0";
            fields[await FindCustomFieldId("Severity")] = new JsonObject { ["value"] = "normal" };
            fields[await FindCustomFieldId("Defect Type")] = new JsonObject { ["value"] = "Functional" };
            //fields[await FindCustomFieldId("Variant")] = JsonNode.Parse($"[{{\"value\": \"N/A\"}}]");
            fields[await FindCustomFieldId("Issue Category")] = new JsonObject { ["value"] = "General" };
            fields[await FindCustomFieldId("Test Bench")] = new JsonObject { ["value"] = "N/A" };
            fields[await FindCustomFieldId("Test Case Source")] = JsonNode.Parse($"[{{\"value\": \"N/A\"}}]");

            if (_mockingModeEnable)
            {
                Console.WriteLine($"payload={payload}");
                return null;
            }

            var createIssueUrl = $"{_serverUrl}/rest/api/2/issue";
            var json = payload.ToJsonString();
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync(createIssueUrl, content);

            if (response.StatusCode == System.Net.HttpStatusCode.Created)
            {
                var responseText = await response.Content.ReadAsStringAsync();
                return JsonNode.Parse(responseText);
            }
            else
            {
                var responseText = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"HTTP error occurred: Status Code: {response.StatusCode}, Response Body: {responseText}");
                return null;
            }
        }

        public async Task<JsonNode> GetOrCreateEpic(string projectKey, string epicName)
        {
            if (_mockingModeEnable)
            {
                Console.WriteLine($"mock: get_or_create_epic project_key={projectKey} epic_name={epicName}");
                return null;
            }

            var epicTicket = await FindEpic(projectKey, epicName);
            if (epicTicket != null)
            {
                return epicTicket;
            }

            var epicNameCustomFieldId = await FindCustomFieldId("Epic Name");

            var payload = new JsonObject
            {
                ["fields"] = new JsonObject
                {
                    ["project"] = new JsonObject { ["key"] = projectKey },
                    ["summary"] = epicName,
                    ["description"] = epicName,
                    ["issuetype"] = new JsonObject { ["name"] = "Epic" }
                }
            };

            var fields = payload["fields"].AsObject();
            fields[epicNameCustomFieldId] = epicName;

            // Mandatory fields - commented out to test without them
            // Note: These may not be required for Epic creation or may have different valid values
            fields[await FindCustomFieldId("Functional Area")] = new JsonObject { ["value"] = "N/A" };
            fields[await FindCustomFieldId("Error Type")] = new JsonObject { ["value"] = "N/A" };
            fields[await FindCustomFieldId("Revision Where-Found")] = "0";
            fields[await FindCustomFieldId("Severity")] = new JsonObject { ["value"] = "normal" };
            fields[await FindCustomFieldId("Defect Type")] = new JsonObject { ["value"] = "Functional" };
            //fields[await FindCustomFieldId("Variant")] = JsonNode.Parse($"[{{\"value\": \"N/A\"}}]");
            fields[await FindCustomFieldId("Test Bench")] = new JsonObject { ["value"] = "N/A" };
            fields[await FindCustomFieldId("Test Case Source")] = JsonNode.Parse($"[{{\"value\": \"N/A\"}}]");
            fields[await FindCustomFieldId("Issue Category")] = new JsonObject { ["value"] = "General" };

            if (_mockingModeEnable)
            {
                Console.WriteLine($"payload={payload}");
                return null;
            }

            var createIssueUrl = $"{_serverUrl}/rest/api/2/issue";
            var json = payload.ToJsonString();
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync(createIssueUrl, content);

            if (response.StatusCode == System.Net.HttpStatusCode.Created)
            {
                var responseText = await response.Content.ReadAsStringAsync();
                return JsonNode.Parse(responseText);
            }
            else
            {
                var responseText = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"HTTP error occurred: Status Code: {response.StatusCode}, Response Body: {responseText}");
                return null;
            }
        }

        public async Task AddWatchers(string ticketId, string[] watcherUsernames)
        {
            var url = $"{_serverUrl}/rest/api/2/issue/{ticketId}/watchers";

            foreach (var watcherUsername in watcherUsernames)
            {
                var content = new StringContent($"\"{watcherUsername}\"", Encoding.UTF8, "application/json");
                var response = await _httpClient.PostAsync(url, content);

                if (response.StatusCode == System.Net.HttpStatusCode.NoContent)
                {
                    Console.WriteLine($"Watcher {watcherUsername} added successfully.");
                }
                else
                {
                    var responseText = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"Failed to add watcher {watcherUsername}. Status code: {response.StatusCode}, Response: {responseText}");
                }
            }
        }

        public async Task CreateComponents(string projectKey, Dictionary<string, string> componentsAndOwners)
        {
            var url = $"{_serverUrl}/rest/api/3/component";

            foreach (var kvp in componentsAndOwners)
            {
                var componentName = kvp.Key;
                var ownerName = kvp.Value;

                var payload = new JsonObject
                {
                    ["name"] = componentName,
                    ["project"] = projectKey,
                    ["leadUserName"] = ownerName
                };

                var json = payload.ToJsonString();
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                var response = await _httpClient.PostAsync(url, content);

                if (response.StatusCode != System.Net.HttpStatusCode.Created)
                {
                    var responseText = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"Failed to create component {componentName}: {response.StatusCode} {responseText}");
                }
                else
                {
                    Console.WriteLine($"Component {componentName} created successfully");
                }
            }
        }

        public async Task CreateReleases(string projectKey, Dictionary<string, (string startDate, string endDate)> releasesWithDates)
        {
            var url = $"{_serverUrl}/rest/api/3/version";

            foreach (var kvp in releasesWithDates)
            {
                var releaseName = kvp.Key;
                var (startDate, endDate) = kvp.Value;

                var payload = new JsonObject
                {
                    ["name"] = releaseName,
                    ["project"] = projectKey,
                    ["startDate"] = startDate,
                    ["releaseDate"] = endDate
                };

                var json = payload.ToJsonString();
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                var response = await _httpClient.PostAsync(url, content);

                if (response.StatusCode != System.Net.HttpStatusCode.Created)
                {
                    var responseText = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"Failed to create release {releaseName}: {response.StatusCode} {responseText}");
                }
                else
                {
                    Console.WriteLine($"Release {releaseName} created successfully");
                }
            }
        }

        public JsonNode[] TextToJiraJson(string text)
        {
            var lines = text.Trim().Split('\n');
            var content = new List<JsonNode>();
            var currentTable = new List<string>();

            void AddTableToContent(List<string> tableLines)
            {
                if (tableLines.Count == 0) return;

                var headers = tableLines[0].Trim('|').Split('|');
                var rows = tableLines.Skip(1).Select(line => line.Trim('|').Split('|')).ToList();

                var tableContent = new List<JsonNode>();

                // Add headers
                var headerRow = new JsonObject
                {
                    ["type"] = "tableRow",
                    ["content"] = new JsonArray(headers.Select(header => new JsonObject
                    {
                        ["type"] = "tableHeader",
                        ["content"] = new JsonArray(new JsonObject
                        {
                            ["type"] = "text",
                            ["text"] = header.Trim()
                        })
                    }).ToArray())
                };
                tableContent.Add(headerRow);

                // Add rows
                foreach (var row in rows)
                {
                    var rowContent = new JsonObject
                    {
                        ["type"] = "tableRow",
                        ["content"] = new JsonArray()
                    };
                    var rowArray = rowContent["content"].AsArray();

                    foreach (var cell in row)
                    {
                        JsonNode cellContent;
                        if (cell.Trim().StartsWith("http://") || cell.Trim().StartsWith("https://"))
                        {
                            cellContent = new JsonObject
                            {
                                ["type"] = "inlineCard",
                                ["attrs"] = new JsonObject { ["url"] = cell.Trim() }
                            };
                        }
                        else
                        {
                            cellContent = new JsonObject
                            {
                                ["type"] = "text",
                                ["text"] = cell.Trim()
                            };
                        }
                        rowArray.Add(new JsonObject
                        {
                            ["type"] = "tableCell",
                            ["content"] = new JsonArray(cellContent)
                        });
                    }
                    tableContent.Add(rowContent);
                }

                content.Add(new JsonObject
                {
                    ["type"] = "table",
                    ["content"] = new JsonArray(tableContent.ToArray())
                });
            }

            foreach (var line in lines)
            {
                if (line.StartsWith('|') && line.EndsWith('|'))
                {
                    currentTable.Add(line);
                }
                else
                {
                    if (currentTable.Count > 0)
                    {
                        AddTableToContent(currentTable);
                        currentTable.Clear();
                    }

                    if (line.Trim().StartsWith("http://") || line.Trim().StartsWith("https://"))
                    {
                        content.Add(new JsonObject
                        {
                            ["type"] = "paragraph",
                            ["content"] = new JsonArray(new JsonObject
                            {
                                ["type"] = "inlineCard",
                                ["attrs"] = new JsonObject { ["url"] = line.Trim() }
                            })
                        });
                    }
                    else
                    {
                        content.Add(new JsonObject
                        {
                            ["type"] = "paragraph",
                            ["content"] = new JsonArray(new JsonObject
                            {
                                ["type"] = "text",
                                ["text"] = line.Trim()
                            })
                        });
                    }
                }
            }

            if (currentTable.Count > 0)
            {
                AddTableToContent(currentTable);
            }

            return content.ToArray();
        }

        public void Dispose()
        {
            _httpClient?.Dispose();
        }
    }
}