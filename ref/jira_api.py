import tkinter as tk
from tkinter import filedialog, messagebox, ttk
import pandas as pd
import requests
import json
from requests.auth import HTTPBasicAuth
import base64
import os
from datetime import datetime

class jira_api:
    def __init__(self,server_url=None,user=None,password=None,mocking_mode_enable=False):
       
        # Default Jira server URL
        self.mocking_mode_enable=mocking_mode_enable
        if(self.mocking_mode_enable):
            print(f"Enabled Mock Mode")
        self.login(server_url,user,password)
        self.versions=None
        self.component_fields=None
        
        
    def login(self,server_url,username,password):
        self.server_url = server_url
        self.username=username
        self.password=password
        self.auth = None
        if(self.password is not None):
            self.auth = HTTPBasicAuth(self.username, self.password)
        return self.auth

    def setup_project(self,project_key):
        if(self.versions is None):
            self.versions=self.get_version_ids(project_key)
        if(self.component_fields is None):
            self.component_fields=self.get_all_field_values( project_key,"Component/s")
            
              
    def issue_key_to_link(self, issue_key):
        return f"{self.server_url}/browse/{issue_key}"   
             
    def find_ticket(self,project_key,summary_string, issuetype=None):

        # Set up headers
        headers = {
            "Accept": "application/json"
        }
        
        # Define the JQL query to search for the summary with the specific issue type
        
        jql_query = f"project = {project_key} AND summary ~ \"{summary_string}\""
        
        if(issuetype is not None):
            jql_query = f"project = {project_key} AND summary ~ \"{summary_string}\" AND issuetype = \"{issuetype}\""
        
        # Define the parameters for the search
        params = {
            "jql": jql_query,
            "fields": "key"
        }
        
        # Make the request to the Jira API
        print(params)
        response = requests.get(f"{self.server_url}/rest/api/2/search", headers=headers, auth=self.auth, params=params)
        
        # Check if the request was successful
        if response.status_code == 200:
            # Parse the JSON response
            data = response.json()
            
            # Check if any issues were found
            if data['issues']:
                # Return the list of issues found
                return data['issues']
            else:
                return None
        else:
            # Handle the error
            response.raise_for_status()

    def find_epic(self, project_key,epic_string):
       
        # Set up headers
        headers = {
            "Accept": "application/json"
        }
        # Define the JQL query to search for the epic
        jql_query = f"project = {project_key} AND summary ~ \"{epic_string}\" AND issuetype = Epic"
        
        # Define the parameters for the search
        params = {
            "jql": jql_query,
            "fields": "key"
        }
        
        # Make the request to the Jira API
        response = requests.get(f"{self.server_url}/rest/api/2/search", headers=headers, auth=self.auth, params=params)
        
        # Check if the request was successful
        if response.status_code == 200:
            # Parse the JSON response
            data = response.json()
            
            # Check if any issues were found
            if data['issues']:
                # Return the key of the first issue found
                return data['issues'][0]
            else:
                return None
        else:
            # Handle the error
            response.raise_for_status()

    # Function to get all fields
    def get_all_fields(self):
        url = f"{self.server_url}/rest/api/2/field"
        response = requests.get(url, auth=self.auth)
        return response.json()

    # Function to get issue types and fields for a project
    def get_issue_types_and_fields(self,project_key):
        url = f"{self.server_url}/rest/api/2/issue/createmeta?projectKeys={project_key}&expand=projects.issuetypes.fields"
        response = requests.get(url, auth=self.auth)
        return response.json()

    # Function to get fields for a specific issue
    def get_fields_for_issue(self,issue_id):
        url = f"{self.server_url}/rest/api/2/issue/{issue_id}/editmeta"
        response = requests.get(url, auth=self.auth)
        return response.json()

    def find_custom_field_id(self, field_name):

        # Set up headers
        self.headers = {
            "Content-Type": "application/json",
            "Accept": "application/json"
        }
        
        # Construct the URL to get all fields
        fields_url = f"{self.server_url}/rest/api/2/field"
        
        # Make the request to get all fields
        response = requests.get(fields_url, headers=self.headers, auth=self.auth)
        
        # Check if the request was successful
        if response.status_code == 200:
            # Parse the JSON response
            fields = response.json()
            
            # Iterate over the fields to find the custom field name
            for field in fields:
                if field_name.lower() == field['name'].lower():
                    return field['id']
            
            # If no matching field is found
            raise ValueError(f"Field '{field_name}' not found")
        else:
            # Handle the error
            response.raise_for_status()

    def get_field_valid_values(self, field_id):
        # Endpoint to get field options
        url = f"{self.server_url}/rest/api/3/field/{field_id}/option"
        
        # Headers
        headers = {
            "Accept": "application/json"
        }
        
        # Make the request
        response = requests.get(url, headers=headers, auth=self.auth)
        
        # Check if the request was successful
        if response.status_code != 200:
            raise Exception(f"Failed to fetch field values: {response.status_code} {response.text}")
        
        # Parse the response
        options = response.json().get('values', [])
        
        # Return the valid values
        return options

    def is_value_in_field(self, field_id, value_to_check):
        # Get the valid values for the field
        valid_values = self.get_field_valid_values(field_id)
        
        # Check if the value is in the valid values
        for value in valid_values:
            if value['value'].lower() == value_to_check.lower():
                return True
        
        return False
    
    def get_issue_key(self,issue):
        return issue['key']

    def get_issue_name(self,issue):
        return issue['name']


        # self.jira_field_mapping = {
        #     'summary': 'summary',
        #     'description': 'description',
        #     'assignee': 'assignee',
        #     'priority': 'priority',
        #     'labels': 'labels',
        #     'components': 'components',
        #     'fix_version': 'fixVersions',
        #     'due_date': 'duedate',
        #     'environment': 'environment',
        #     'reporter': 'reporter',
        #     'project_key': 'project',
        #     'issue_type': 'issuetype',
        #     'severity': 'customfield_12610',
        #     'revision_where_found': 'customfield_13209',
        #     'functional_area': 'customfield_14007',
        #     'epic_link': EPIC_LINK_FIELD_ID,
        #     'custom_field': 'customfield_'
        # }


    # milestone_string = 'Milestone 1'
    # label = 'bug'
    # component = 'backend'
    # reporter = 'reporter_username'
    # assignee = 'assignee_username'
    # due_date = '2023-12-31'
    # parent_key = 'YOUR_PARENT_KEY'
    def create_payload(self, project_key, epic_link, summary, description, issue_type, label=None, components=None, reporter=None, assignee=None,milestone_string=None,parent_key=None,due_date=None):

        epic_link_custom_field_id=self.find_custom_field_id("Epic Link")
        milestone_id=None

        if(self.versions is None):
            self.versions=self.get_version_ids(project_key)
        if(self.component_fields is None):
            self.component_fields=self.get_all_field_values( project_key,"Component/s")

        if(milestone_string is not None):# and self.is_value_in_field(milestone_custom_field_id,milestone_string)):
            milestone_id=self.find_version_id_by_named(milestone_string)
        if(description is None ):
            description=summary
        payload = {
            "fields": {
                "project": {
                    "key": project_key
                },
                "summary": summary,
                "description": self.text_to_jira_json(description),
                "issuetype": {
                    "name": issue_type
                }
            }
        }
        if(epic_link):
            payload["fields"][epic_link_custom_field_id]=epic_link
        if(milestone_id):
            payload["fields"]["fixVersions"]=[{"id": milestone_id}]
        if parent_key:
            payload["fields"]["parent"] = {
                "key": parent_key
            }

        if label is not None:
            payload["fields"]["labels"] = [label]
        if components is not None:
            ids=self.find_components_id_by_named(components)
            if(ids is not None):
                components_list=[]
                for id in ids:
                    components_list.append({"id":id})
                payload["fields"]["components"] = components_list
        if reporter is not None:
            payload["fields"]["reporter"] = {"name": reporter}
        if assignee is not None:
            payload["fields"]["assignee"] = {"name": assignee}
        if due_date is not None:
            payload["fields"]["duedate"] = due_date

        #mandetory fields
        payload['fields'][self.find_custom_field_id("Functional Area")]={"value": "N/A"}
        payload['fields'][self.find_custom_field_id("Error Type")]={"value": "N/A"}
        payload['fields'][self.find_custom_field_id("Revision Where-Found")]="0" 
        payload['fields'][self.find_custom_field_id("Severity")]={"value": "normal"} 
        payload['fields'][self.find_custom_field_id("Defect Type")]={"value": "Functional"} 
        payload['fields'][self.find_custom_field_id("Variant")]=[{"value": "N/A"}]
        return payload
    
    def create_or_update_ticket(self, payload):
        
        if(self.mocking_mode_enable):
            print(f"mock: created ticket with payload={payload}")
            return
        ticket=self.find_ticket(payload["fields"]["project"]['key'],payload["fields"]["summary"])
        
        # Set up headers
        headers = {
            "Accept": "application/json",
            "Content-Type": "application/json"
        }
        
        
        
        # Construct the create issue URL

        if(ticket is not None):
            if(len(ticket)>1):
                print("Multiple tickets found. cannot create or update ticket")
                for t in ticket:
                    tk=t['key']
                    print(f"ticket key={tk}")
                return None
            ticket=ticket[0]            
            ticket_id=ticket['key']
            print(f"updating {ticket_id}")
            create_issue_url = f"{self.server_url}/rest/api/2/issue/{ticket_id}"
        
        
            # Make the request to create the issue
            response = requests.put(create_issue_url, headers=headers, auth=self.auth, json=payload)

            # Check if the request was successful
            if response.status_code == 204:
                # Parse the JSON response
                print("Ticket updated successfully.")
                return ticket
            else:
                print(f"Failed to update ticket. Status code: {response.status_code}, Response: {response.text}")

                return None
        else:
            create_issue_url = f"{self.server_url}/rest/api/2/issue"
            
            print("creating ticket")
        
        
            # Make the request to create the issue
            response = requests.post(create_issue_url, headers=headers, auth=self.auth, json=payload)

            # Check if the request was successful
            if response.status_code == 201:
                # Parse the JSON response
                data = response.json()

                return data
            else:
                try:
                    response.raise_for_status()
                except requests.exceptions.HTTPError as http_err:
                    print(f'HTTP error occurred: {http_err}')  # Print the HTTP error
                    print(f'Status Code: {response.status_code}')  # Print the status code
                    print(f'Response Body: {response.text}')  # Print the response body
                return None            

    def update_milestone(self, ticket_id, milestone):
        create_issue_url = f"{self.server_url}/rest/api/2/issue/{ticket_id}"
        release_id = self.find_version_id_by_named(milestone)
        if(release_id is None):
            print(f"Release {milestone} not found")
            return
        headers = {
            "Accept": "application/json",
            "Content-Type": "application/json"
        }
        payload = {
            "update": {
                "fixVersions": [
                    {
                        "set": [{"id": release_id}]
                    }
                ]
            }
        }
        response = requests.put(create_issue_url, json=payload, headers=headers, auth=self.auth)
        
        if response.status_code == 204:
            print(f"ticket_id Release updated successfully to {milestone}.")
        else:
            print(f"Failed to update Fix Version/s. Status code: {response.status_code}, Response: {response.text}")

    def set_blocking_issue(self, issue_key, blocking_issue_key):
        # Set up headers
        
        if(self.mocking_mode_enable):
            print(f"mock: set_blocking_issue issue_key={issue_key} blocking_issue_key={blocking_issue_key}")

        headers = {
            "Accept": "application/json",
            "Content-Type": "application/json"
        }
        
        # Construct the payload for linking the issues with a "Blocks" relationship
        link_payload = {
            "type": {
                "name": "Blocks"
            },
            "inwardIssue": {
                "key": blocking_issue_key
            },
            "outwardIssue": {
                "key": issue_key
            }
        }

        if(self.mocking_mode_enable):
            print(f"payload={link_payload}")
            return             
        # Construct the link issue URL
        link_issue_url = f"{self.server_url}/rest/api/2/issueLink"
        
        # Make the request to link the issues
        link_response = requests.post(link_issue_url, headers=headers, auth=self.auth, json=link_payload)
        
        # Check if the request was successful
        if link_response.status_code != 201:
            # Handle the error
            link_response.raise_for_status()
            return False
        return True

    def link_ticket_to_story(self, issue_key, story_key):
        
        if(self.mocking_mode_enable):
            print(f"mock: link_ticket_to_story issue_key={issue_key} story_key={story_key}")

        # Set up headers
        headers = {
            "Accept": "application/json",
            "Content-Type": "application/json"
        }
        
        # Construct the payload for linking the issues
        link_payload = {
            "type": {
                "name": "Relates"
            },
            "inwardIssue": {
                "key": issue_key
            },
            "outwardIssue": {
                "key": story_key
            }
        }

        if(self.mocking_mode_enable):
            print(f"payload={link_payload}")
            return        
        # Construct the link issue URL
        link_issue_url = f"{self.server_url}/rest/api/2/issueLink"
        
        # Make the request to link the issues
        link_response = requests.post(link_issue_url, headers=headers, auth=self.auth, json=link_payload)
        
        # Check if the request was successful
        if link_response.status_code != 201:
            # Handle the error
            try:
                link_response.raise_for_status()
            except requests.exceptions.HTTPError as http_err:
                print(f'HTTP error occurred: {http_err}')  # Print the HTTP error
                print(f'Status Code: {link_response.status_code}')  # Print the status code
                print(f'Response Body: {link_response.text}')  # Print the response body

        return True
        

    def get_or_create_story(self, project_key, summary, description, epic_link):

        if(self.mocking_mode_enable):
            print(f"mock: get_or_create_story project_key={project_key} summary={summary} description={description} epic_link={epic_link}")


        story_ticket=self.find_ticket(project_key,summary,"Story")
        if(len(story_ticket)>1):
            print("Multiple tickets found. cannot create or update ticket")
            return None

       
        if(story_ticket):        
            story_ticket=story_ticket[0]
            return story_ticket        
        # Set up headers
        headers = {
            "Accept": "application/json",
            "Content-Type": "application/json"
        }
        
        # Define the payload for creating the story
        epic_link_custom_field_id=self.find_custom_field_id("Epic Link")
       
        payload = {
            "fields": {
                "project": {
                    "key": project_key
                },
                "summary": summary,
                "description": description,
                "issuetype": {
                    "name": "Story"
                }
            }
        }
        if(epic_link):
            payload["fields"][epic_link_custom_field_id]=epic_link
        payload['fields'][self.find_custom_field_id("Functional Area")]={"value": "N/A"}
        payload['fields'][self.find_custom_field_id("Error Type")]={"value": "N/A"}
        payload['fields'][self.find_custom_field_id("Revision Where-Found")]="0" 
        payload['fields'][self.find_custom_field_id("Severity")]={"value": "normal"} 
        payload['fields'][self.find_custom_field_id("Defect Type")]={"value": "Functional"} 
        payload['fields'][self.find_custom_field_id("Variant")]=[{"value": "N/A"}]
        payload['fields'][self.find_custom_field_id("Issue Category")]={"value": "General"}
        payload['fields'][self.find_custom_field_id("Test Bench")]={"value": "N/A"}
        payload['fields'][self.find_custom_field_id("Test Case Source")]=[{"value": "N/A"}]

        if(self.mocking_mode_enable):
            print(f"payload={payload}")
            return
        # Construct the create issue URL
        create_issue_url = f"{self.server_url}/rest/api/2/issue"
        
        # Make the request to create the issue
        response = requests.post(create_issue_url, headers=headers, auth=self.auth, json=payload)
        
        # Check if the request was successful
        if response.status_code == 201:
            # Parse the JSON response
            data = response.json()

            return data
        else:
            # Handle the error
            try:
                response.raise_for_status()
            except requests.exceptions.HTTPError as http_err:
                print(f'HTTP error occurred: {http_err}')  # Print the HTTP error
                print(f'Status Code: {response.status_code}')  # Print the status code
                print(f'Response Body: {response.text}')  # Print the response body

    def get_or_create_epic(self, project_key, epic_name):


        if(self.mocking_mode_enable):
            print(f"mock: get_or_create_epic project_key={project_key} epic_name={epic_name}")

        epic_ticket=self.find_epic(project_key,epic_name)
        if(epic_ticket):
            return epic_ticket
        # Set up headers
        headers = {
            "Accept": "application/json",
            "Content-Type": "application/json"
        }
        
        # Define the payload for creating the epic
        epic_name_custom_field_id=self.find_custom_field_id("Epic Name")
        payload = {
            "fields": {
                "project": {
                    "key": project_key
                },
                "summary": epic_name,
                "description": epic_name,
                "issuetype": {
                    "name": "Epic"
                },
                epic_name_custom_field_id: epic_name  
            }
        }
        payload['fields'][self.find_custom_field_id("Functional Area")]={"value": "N/A"}
        payload['fields'][self.find_custom_field_id("Error Type")]={"value": "N/A"}
        payload['fields'][self.find_custom_field_id("Revision Where-Found")]="0" 
        payload['fields'][self.find_custom_field_id("Severity")]={"value": "normal"} 
        payload['fields'][self.find_custom_field_id("Defect Type")]={"value": "Functional"} 
        payload['fields'][self.find_custom_field_id("Variant")]=[{"value": "N/A"}]
        payload['fields'][self.find_custom_field_id("Test Bench")]={"value": "N/A"}
        payload['fields'][self.find_custom_field_id("Test Case Source")]=[{"value": "N/A"}]
        payload['fields'][self.find_custom_field_id("Issue Category")]={"value": "General"}
        
        if(self.mocking_mode_enable):
            print(payload)
            return
        # Construct the create issue URL
        create_issue_url = f"{self.server_url}/rest/api/2/issue"
        
        # Make the request to create the issue
        response = requests.post(create_issue_url, headers=headers, auth=self.auth, json=payload)
        
        # Check if the request was successful
        if response.status_code == 201:
            # Parse the JSON response
            data = response.json()

            return data
        else:
            # Handle the error
            try:
                response.raise_for_status()
            except requests.exceptions.HTTPError as http_err:
                print(f'HTTP error occurred: {http_err}')  # Print the HTTP error
                print(f'Status Code: {response.status_code}')  # Print the status code
                print(f'Response Body: {response.text}')  # Print the response body

    def get_version_ids(self,project_key):
        print(f"retrieved all milestone ids")
        url = f"{self.server_url}/rest/api/2/project/{project_key}/versions"
        headers = {
            "Accept": "application/json"
        }
        
        response = requests.get(url, headers=headers, auth=self.auth)
        
        if response.status_code == 200:
            self.versions = response.json()
            
            print(f"milestone values:")
            for version in self.versions:
                version_name= version['name']
                print(f'{version_name}')
            return self.versions
        else:
            print(f"Failed to retrieve versions. Status code: {response.status_code}")
            return None
    def find_version_id_by_named(self, version_name):
        if(self.versions is not None):
            for version in self.versions:
                if version['name'].lower() == version_name.lower():
                    return version['id']
        return None

    def get_all_field_values(self,project_key,field_name):
        field_id=self.find_custom_field_id(field_name)
        print(f"{field_name} values:")
        if(field_id is None):
            print(f"field_id not found for field name {field_name}")
            return
        url = f"{self.server_url}/rest/api/2/project/{project_key}/{field_id}"
        headers = {
            "Accept": "application/json"
        }
        response = requests.get(url, headers=headers, auth=self.auth)
        
        if response.status_code == 200:
            field_values = response.json()
            for component in field_values:
                print(f"ID: {component['id']}, Name: {component['name']}")
            return field_values
        else:
            print(f"Failed to get field values. Status code: {response.status_code}, Response: {response.text}")
            return None
        
    def find_components_id_by_named(self, component_names):
        ids=[]
        if(self.component_fields is not None):
            for comp_name in component_names:
                for comp in self.component_fields:
                    if comp['name'].lower() == comp_name.lower():
                        ids.append(comp['id'])
        return ids
    
    def find_component_leads_names(self, component_names):
        leads=[]
        if(self.component_fields is not None):
            if("All" in component_names):
                leads = [component['lead']['name'] for component in self.component_fields if 'lead' in component]
            else:
                leads = [component['lead']['name'] for component in self.component_fields if 'lead' in component and component['name'] in component_names]

        return list(set(leads))
    
    def add_watchers(self, ticket_id, watcher_usernames):
        url = f"{self.server_url}/rest/api/2/issue/{ticket_id}/watchers"
        headers = {
            "Accept": "application/json",
            "Content-Type": "application/json"
        }
        
        for watcher_username in watcher_usernames:
            response = requests.post(url, headers=headers, auth=self.auth, json=watcher_username)
            
            if response.status_code == 204:
                print(f"Watcher {watcher_username} added successfully.")
            else:
                print(f"Failed to add watcher {watcher_username}. Status code: {response.status_code}, Response: {response.text}")

    def create_components(self, project_key, components_and_owners):
        # Endpoint to create a component
        url = f"{self.server_url}/rest/api/3/component"
        
        # Headers
        headers = {
            "Accept": "application/json",
            "Content-Type": "application/json"
        }
        
        # Create each component
        for component_name, owner_name in components_and_owners.items():
            payload = {
                "name": component_name,
                "project": project_key,
                "leadUserName": owner_name
            }
            
            # Make the request to create the component
            response = requests.post(url, headers=headers, auth=self.auth, json=payload)
            
            # Check if the request was successful
            if response.status_code != 201:
                print(f"Failed to create component {component_name}: {response.status_code} {response.text}")
            else:
                print(f"Component {component_name} created successfully")
    
    def create_releases(self, project_key, releases_with_dates):
        # Endpoint to create a version (release)
        url = f"{self.server_url}/rest/api/3/version"
        
        # Headers
        headers = {
            "Accept": "application/json",
            "Content-Type": "application/json"
        }
        
        # Create each release
        for release_name, (start_date, end_date) in releases_with_dates.items():
            payload = {
                "name": release_name,
                "project": project_key,
                "startDate": start_date,
                "releaseDate": end_date
            }
            
            # Make the request to create the release
            response = requests.post(url, headers=headers, auth=self.auth, json=payload)
            
            # Check if the request was successful
            if response.status_code != 201:
                print(f"Failed to create release {release_name}: {response.status_code} {response.text}")
            else:
                print(f"Release {release_name} created successfully")
    def text_to_jira_json(self, text):
        lines = text.strip().split('\n')
        content = []
        current_table = []

        def add_table_to_content(table_lines):
            if not table_lines:
                return
            headers = table_lines[0].strip('|').split('|')
            rows = [line.strip('|').split('|') for line in table_lines[1:]]

            table_content = []

            # Add headers
            header_row = {
                "type": "tableRow",
                "content": [{"type": "tableHeader", "content": [{"type": "text", "text": header.strip()}]} for header in headers]
            }
            table_content.append(header_row)

            # Add rows
            for row in rows:
                row_content = {
                    "type": "tableRow",
                    "content": []
                }
                for cell in row:
                    if cell.startswith("http://") or cell.startswith("https://"):
                        cell_content = {"type": "inlineCard", "attrs": {"url": cell.strip()}}
                    else:
                        cell_content = {"type": "text", "text": cell.strip()}
                    row_content["content"].append({"type": "tableCell", "content": [cell_content]})
                table_content.append(row_content)

            content.append({
                "type": "table",
                "content": table_content
            })

        for line in lines:
            if line.startswith('|') and line.endswith('|'):
                current_table.append(line)
            else:
                if current_table:
                    add_table_to_content(current_table)
                    current_table = []
                if line.startswith("http://") or line.startswith("https://"):
                    content.append({
                        "type": "paragraph",
                        "content": [{"type": "inlineCard", "attrs": {"url": line.strip()}}]
                    })
                else:
                    content.append({
                        "type": "paragraph",
                        "content": [{"type": "text", "text": line.strip()}]
                    })

        if current_table:
            add_table_to_content(current_table)

        return content
