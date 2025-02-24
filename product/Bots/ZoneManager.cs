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
using AdaptiveCards.Templating;
using Newtonsoft.Json;
using Microsoft.Bot.Builder.Integration.AspNet.Core;
using System.Collections.Concurrent;
using System.Collections;

namespace ZoneManager {
 
    // Root JSON object
public class CloudflareApiResponse
{
    public bool Success { get; set; }
    public List<Zone>? Result { get; set; }
    [JsonProperty(PropertyName = "result_info")] 
    public ResultInfo? ResultInfo { get; set; }
}

// Result info object
public class ResultInfo
{
    public int Count { get; set; }
    public int Page { get; set; }
    public int PerPage { get; set; }
    public int TotalCount { get; set; }
}

// Zone object
public class Zone
{
    public string? Id { get; set; }
    public string? Name { get; set; }
    public string? Status { get; set; }
    public string? Paused { get; set; }
    public Account? Account { get; set; }
    [JsonProperty(PropertyName = "created_on")]
    public string? CreatedOn { get; set; }
    [JsonProperty(PropertyName = "modified_on")]
    public string? LastModified { get; set; }
    public Meta? Meta { get; set; }
    [JsonProperty(PropertyName = "name_servers")]
    public List<string>? NameServers { get; set; }
    public Plan Plan { get; set; }
}

// Account object
public class Account
{
    public string? Id { get; set; }
    public string? Name { get; set; }
}

// Meta object
public class Meta
{
    public bool CdnOnly { get; set; }
    public bool DnsOnly { get; set; }
    public int PageRuleQuota { get; set; }
}

// Plan object
public class Plan
{
    public string? Id { get; set; }
    public string? Name { get; set; }
    public float? Price { get; set; }
    public string? Currency { get; set; }
    public string? Frequency { get; set; }
    public bool ExternallyManaged { get; set; }
}



    public class ZoneManager {

        public static async Task locust(String input, ITurnContext<IMessageActivity> turnContext, CancellationToken cancellationToken) {
            if (input.Contains("list"))
                await list(turnContext, cancellationToken);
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
            string url = "https://api.cloudflare.com/client/v4/zones";
            string authorizationToken = "bjiHTfSjV6yhspETIb5RU_YmImak8aToGhfxLhiG";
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

                        // product = await response.Content.ReadAsAsync<Product>();
                        // Deserialize JSON response into a predefined class to be able to access the information
                        CloudflareApiResponse? result = JsonConvert.DeserializeObject<CloudflareApiResponse>(responseData); //new System.Text.Json.JsonSerializerOptions{PropertyNameCaseInsensitive = true}
                        
                        // Formulate a response
                        string reply = result.ResultInfo.Count.ToString() + " result found:\n\n**URL:** " + result.Result[0].Name + " (" + result.Result[0].Status + ") (" + result.Result[0].Paused + ")\n\n**Created on:** " + result.Result[0].CreatedOn + "\n\n**Last Modified:** " + result.Result[0].LastModified + "\n\n**Owner:** " + result.Result[0].Account.Name + "\n\n**Plan:** " + result.Result[0].Plan.Name + " (" + result.Result[0].Plan.Currency + string.Format("{0:N2}", result.Result[0].Plan.Price) + ")\n\n**Name Servers:** " + string.Join(", ", result.Result[0].NameServers);

                        // Create Output
                        var ZoneList1Template = File.ReadAllText(@".\Resources\ZoneList1Template.json");

                        AdaptiveCardTemplate template = new AdaptiveCardTemplate(ZoneList1Template);

                        var prop = new[] {
                            new {
                                key = "URL",
                                value = "" + result.Result[0].Name + " (" + result.Result[0].Status + ") (" + (result.Result[0].Paused == "false" ?  "not p" : "p") + "aused)"
                            },
                            new {
                                key = "Created on",
                                value = $"{result.Result[0].CreatedOn.Substring(0, result.Result[0].CreatedOn.IndexOf('T'))} @ {result.Result[0].CreatedOn.Substring(result.Result[0].CreatedOn.IndexOf('T')+1, 8)} (UTC)"
                            },
                            new {
                                key = "Last Modified",
                                value = $"{result.Result[0].LastModified.Substring(0, result.Result[0].LastModified.IndexOf('T'))} @ {result.Result[0].LastModified.Substring(result.Result[0].LastModified.IndexOf('T')+1, 8)} (UTC)"
                            },
                            new {
                                key = "Owner",
                                value = result.Result[0].Account.Name
                            },
                            new {
                                key = "Plan",
                                value = "" + result.Result[0].Plan.Name + " (" + result.Result[0].Plan.Currency + string.Format("{0:N2}", result.Result[0].Plan.Price) +")"
                            },
                            new {
                                key = "Name Servers",
                                value = string.Join(", ", result.Result[0].NameServers)
                            }
                        };
                        var replyCard = new {
                            title = "DNS Result",
                            description = result.Result[0].Name,
                            sender = "https://assets.snow562.com/images/projects/locust.png",
                            viewUrl = $"https://dash.cloudflare.com/{result.Result[0].Account.Id}/{result.Result[0].Name}",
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
        }

    }
}