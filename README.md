# A Chat Bot To Manage Security Services

## Aim
Develop a Chatbot for MS Teams or Slack to manage a security service via an API.

## Background
Productivity tools such as MS Teams and Slack have made it easier to integrate access to other services and APIs via chatbots. These bots can be used to set calendar invites, notify team members about new commits to a repository or make polls (among other things). Many managed security services today provide, in addition to the standard web interface, API entry points so the customers can customise their experience and access their services in an automated way. These APIs are normally used in other web based applications. In this project we want to develop a chat bot so we can interact with one of these APIs via Slack or MS Teams.

## Early Deliverables
1. A report describing current approaches to integrate apps into MS Teams and Slack ✔️
2. A report with an overview of possible security services to integrate in the chatbot (VirusTotal, etc.) ✔️
3. A proof of concept app for either MS Teams and Slack (following the tutorials would be enough) ✔️

## Final Deliverables
1. A chatbot that allows users to access the functionality of a specific API via MS Teams or Slack (the bot may include a setup phase were API keys need to be provided) ❌
2. A test suite to verify that all implemented tests work as intended ❌
3. A security analysis of the chatbot app ❌
4. A user manual for the bot ❌
5. A critical comparison with related works ❌


# Deployment
[comment]: # (Follow the instructions in this Microsoft guide. https://learn.microsoft.com/en-us/microsoftteams/platform/sbs-teams-conversation-bot?tabs=dev)
## Getting the Dev Tunnel Reverse Proxy set up
1. Open the solution in Visual Studio.
2. In the debug dropdown list, select **Dev Tunnels (no active tunnel)** > **Create a Tunnel....**
3. Fill in the pop-up window - Choose the **Temporary** tunnel type and **Public** access.
4. Run the application in debug mode.
5. Go to Visual Studio, select View > Output.
6. From the Output console dropdown menu, select Dev Tunnels. The Output console shows the dev tunnel URL.

## Changing endpoints
1. Go to your Azure portal.
2. Go to **Azure Bot** > **Settings** > **Configuration** > **Messaging Endpoint** and set the URL to `<dev tunnel url>/api/messages`
3. Go to **App Registrations** > **<Your Bot Entity>** > **Authentication** > **Web Redirect URIs** and set the URL to `<dev tunnel url>/auth-end`
4. Go to **App Registrations** > **<Your Bot Entity>** > **Expose an API** -> **Application ID URI** and set the URL to `<dev tunnel url>/<application id>`

## Accessing the bot on Teams
1. Open Microsoft Teams on an Admin account
2. Go to **Apps** > **Manage your apps** > **Upload an app** > **Upload an app to your organisation's app catalogue**
3. Upload the manifest.zip file found in `product/TeamsApp/appPackage`
4. Select **Add**, then **Open** to use the bot in the personal space.
5. You can now interact with the bot!