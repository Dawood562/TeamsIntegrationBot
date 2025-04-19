using AdaptiveCards.Templating;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using Microsoft.Bot.Builder;
using Microsoft.Bot.Builder.Teams;
using Microsoft.Bot.Connector.Authentication;
using Microsoft.Bot.Schema;
using Microsoft.Bot.Schema.Teams;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using Microsoft.Bot.Builder.Integration.AspNet.Core;
using System.Collections.Concurrent;
using System.Collections;
using KeyHandler;

namespace ZoneManager {
    public class ZoneManager {

        /// <summary>
        /// Handles queries related to zones.
        /// </summary>
        /// <param name="input"></param>
        /// <param name="turnContext"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public static async Task locust(String input, ITurnContext<IMessageActivity> turnContext, CancellationToken cancellationToken) {
            if (input.ToLower().Contains("list"))
                await list(turnContext, cancellationToken);
            else if (input.ToLower().Contains("info"))
                await info(input.Substring("zone info ".Length), turnContext, cancellationToken);
            else if (input.ToLower().Contains("settings"))
                await settings(input.Substring(input.IndexOf("settings")+"settings ".Length, 32), turnContext, cancellationToken);
            else
                await turnContext.SendActivityAsync("An unknown exception occured.");
        }

        /// <summary>
        /// Returns the zones owned by a user.
        /// </summary>
        /// <param name="turnContext"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public static async Task list(ITurnContext<IMessageActivity> turnContext, CancellationToken cancellationToken)
        {
            ZoneListResponse result = null;
            // Get environment auth token
            string authorizationToken = KeyHandler.KeyHandler.getUserKey(turnContext.Activity.From.Id);
            // If no auth token is returned, the user has not set up their token
            if (authorizationToken == null) {
                await turnContext.SendActivityAsync(MessageFactory.Text($"Error: You have not set up your authorization token. Please use `token <insert token here>` to set it up!"), cancellationToken);
                return;
            }

            // Get list of domains
            string url = "https://api.cloudflare.com/client/v4/zones";
            using (HttpClient client = new HttpClient())
            {
                try
                {
                    // Set the authorization header
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authorizationToken);

                    // Perform the GET request
                    HttpResponseMessage response = await client.GetAsync(url);
                    if (response.IsSuccessStatusCode)
                    {
                        // Read the response content
                        var responseData = await response.Content.ReadAsStringAsync();

                        // Deserialize JSON response into a predefined class to be able to access the information
                        result = JsonConvert.DeserializeObject<ZoneListResponse>(responseData);
                    }
                    // If the request failed (i.e. HTTP code 3xx, 4xx, 5xx)
                    else
                    {
                        // Inform user of the error - this is related to Cloudflare so is unlikely to be my fault, and even if it is it will provide me with an adequate description to fix it.
                        await turnContext.SendActivityAsync(MessageFactory.Text($"Error: \"{response.StatusCode}\" - {response.ReasonPhrase}"), cancellationToken);
                    }
                }
                // If an error occurs, such as if the data format changes and I have not updated my model to match this
                catch (Exception ex)
                {
                    Console.WriteLine($"Exception: {ex.Message}");
                    await turnContext.SendActivityAsync(MessageFactory.Text("An unknown exception occured."), cancellationToken);
                }
            }

            // If a valid response was returned
            if (result != null) {
                List<CardAction> buttons = new List<CardAction>() {};
                List<Zone> zones = result.Result;
                // For loop - create buttons
                for (int i = 0; i < (result.ResultInfo.Count > 15 ? 15 : zones.Count); i++) {
                    buttons.Add(new CardAction {
                        Type = ActionTypes.MessageBack,
                        Title = zones[i].Name,
                        Text = "zone info " + zones[i].Id
                        });
                }
                // Send card

                var card = new HeroCard
                {
                    Title = "DNS Results",
                    Subtitle = zones.Count.ToString() + " results found.",
                    Buttons = buttons
                };
                var activity = MessageFactory.Attachment(card.ToAttachment());

                await turnContext.SendActivityAsync(activity, cancellationToken);
            } else {
                await turnContext.SendActivityAsync(MessageFactory.Text("An unknown exception occured."), cancellationToken);
            }
        }

        /// <summary>
        /// Returns information about a specific "zone" owned by a user
        /// </summary>
        /// <param name="zoneID"></param>
        /// <param name="turnContext"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public static async Task info(String zoneID, ITurnContext<IMessageActivity> turnContext, CancellationToken cancellationToken)
        {
            string url = "https://api.cloudflare.com/client/v4/zones/"+zoneID;
            // Get environment auth token
            string authorizationToken = KeyHandler.KeyHandler.getUserKey(turnContext.Activity.From.Id);
            // If no auth token is returned, the user has not set up their token
            if (authorizationToken == null) {
                await turnContext.SendActivityAsync(MessageFactory.Text($"Error: You have not set up your authorization token. Please use `token <insert token here>` to set it up!"), cancellationToken);
                return;
            }
            ZoneInfoResponse result = null;
            using (HttpClient client = new HttpClient())
            {
                try
                {
                    // Set the authorization header
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authorizationToken);

                    // Perform the GET request
                    HttpResponseMessage response = await client.GetAsync(url);
                    if (response.IsSuccessStatusCode)
                    {
                        // Read the response content
                        var responseData = await response.Content.ReadAsStringAsync();

                        // Deserialize JSON response into a predefined class to be able to access the information
                        result = JsonConvert.DeserializeObject<ZoneInfoResponse>(responseData);
                    } else {
                        // Inform user of the error - this is related to Cloudflare so is unlikely to be my fault, and even if it is it will provide me with an adequate description to fix it.
                        await turnContext.SendActivityAsync(MessageFactory.Text($"Error: \"{response.StatusCode}\" - {response.ReasonPhrase}"), cancellationToken);
                    }
                }
                // If an error occurs, such as if the data format changes and I have not updated my model to match this
                catch (Exception ex)
                {
                    Console.WriteLine($"Exception: {ex.Message}");
                    await turnContext.SendActivityAsync(MessageFactory.Text("An unknown exception occured."), cancellationToken);
                }
            }

            // If a valid response was returned
            if (result != null) {
                List<CardAction> buttons = new List<CardAction>() {};
                Zone zone = result.Result;
                // Create Output
                var ZoneInfoTemplate = File.ReadAllText(@".\Resources\Template_ZoneInfo.json");

                AdaptiveCardTemplate template = new AdaptiveCardTemplate(ZoneInfoTemplate);

                var prop = new[] {
                    new {
                        key = "URL",
                        value = "" + zone.Name + " (" + zone.Status + ") (" + (zone.Paused == "false" ?  "not p" : "p") + "aused)"
                    },
                    new {
                        key = "Created on",
                        value = $"{zone.CreatedOn.Substring(0, zone.CreatedOn.IndexOf('T'))} @ {zone.CreatedOn.Substring(zone.CreatedOn.IndexOf('T')+1, 8)} (UTC)"
                    },
                    new {
                        key = "Last Modified",
                        value = $"{zone.LastModified.Substring(0, zone.LastModified.IndexOf('T'))} @ {zone.LastModified.Substring(zone.LastModified.IndexOf('T')+1, 8)} (UTC)"
                    },
                    new {
                        key = "Owner",
                        value = zone.Account.Name
                    },
                    new {
                        key = "Plan",
                        value = "" + zone.Plan.Name + " (" + zone.Plan.Currency + string.Format("{0:N2}", zone.Plan.Price) +")"
                    },
                    new {
                        key = "Name Servers",
                        value = string.Join(", ", zone.NameServers)
                    }
                };
                var replyCard = new {
                    title = "DNS Result",
                    description = zone.Name,
                    sender = "https://assets.snow562.com/images/projects/locust.png",
                    viewUrl = $"https://dash.cloudflare.com/{zone.Account.Id}/{zone.Name}",
                    settingsMsg = "zone settings " + zoneID,
                    properties = prop
                };
                string cardJson = template.Expand(replyCard);
                var attach = new Attachment
                {
                    ContentType = "application/vnd.microsoft.card.adaptive",
                    Content = JsonConvert.DeserializeObject(cardJson),
                };

                // Send output
                await turnContext.SendActivityAsync(MessageFactory.Attachment(attach), cancellationToken);
            } else {
                await turnContext.SendActivityAsync(MessageFactory.Text("An unknown exception occured."), cancellationToken);
            }
        }

        /// <summary>
        /// Returns the settings of a specific "zone" owned by a user
        /// </summary>
        /// <param name="zoneID"></param>
        /// <param name="turnContext"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public static async Task settings(String zoneID, ITurnContext<IMessageActivity> turnContext, CancellationToken cancellationToken)
        {
            string url = "https://api.cloudflare.com/client/v4/zones/"+zoneID+"/settings";
            // Get environment auth token
            string authorizationToken = KeyHandler.KeyHandler.getUserKey(turnContext.Activity.From.Id);
            // If no auth token is returned, the user has not set up their token
            if (authorizationToken == null) {
                await turnContext.SendActivityAsync(MessageFactory.Text($"Error: You have not set up your authorization token. Please use `token <insert token here>` to set it up!"), cancellationToken);
                return;
            }
            ZoneSettingsResponses result = null;
            using (HttpClient client = new HttpClient())
            {
                try
                {
                    // Set the authorization header
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authorizationToken);

                    // Perform the GET request
                    HttpResponseMessage response = await client.GetAsync(url);
                    if (response.IsSuccessStatusCode)
                    {
                        // Read the response content
                        var responseData = await response.Content.ReadAsStringAsync();

                        // Deserialize JSON response into a predefined class to be able to access the information
                        result = JsonConvert.DeserializeObject<ZoneSettingsResponses>(responseData);
                    } else {
                        // Inform user of the error - this is related to Cloudflare so is unlikely to be my fault, and even if it is it will provide me with an adequate description to fix it.
                        await turnContext.SendActivityAsync(MessageFactory.Text($"Error: \"{response.StatusCode}\" - {response.ReasonPhrase}"), cancellationToken);
                    }
                }
                // If an error occurs, such as if the data format changes and I have not updated my model to match this
                catch (Exception ex)
                {
                    Console.WriteLine($"Exception: {ex.Message}");
                    await turnContext.SendActivityAsync(MessageFactory.Text("An unknown exception occured."), cancellationToken);
                }
            }

            // If a valid response was returned
            if (result != null) {
                // Filter through the settings for ones that can be edited
                List<ZoneSettingsResponse> editableSettings = result.Result.Where(setting => setting.Editable).ToList();
                // Formulate a response
                string toSend = "";
                foreach (ZoneSettingsResponse setting in editableSettings) {
                    toSend += setting.Id + ", ";
                }

                List<CardAction> buttons = new List<CardAction>();
                foreach (ZoneSettingsResponse setting in editableSettings) {
                    buttons.Add(new CardAction {
                        Type = ActionTypes.MessageBack,
                        Title = setting.Id,
                        Text = "zone setting " + zoneID + " " + setting.Id
                    });
                }

                var card = new HeroCard {
                    Title = "Editable settings for the domain:",
                    Buttons = buttons
                };

                var activity = MessageFactory.Attachment(card.ToAttachment());
                await turnContext.SendActivityAsync(activity, cancellationToken);
            } else {
                await turnContext.SendActivityAsync(MessageFactory.Text("No valid response returned by Cloudflare for zone " + zoneID), cancellationToken);
            }
        }
    }
}