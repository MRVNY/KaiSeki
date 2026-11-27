using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using Newtonsoft.Json.Linq;
using System.Text;
using System.Threading.Tasks;
using CommunityToolkit.Maui.Alerts;
using Microsoft.Maui.Storage;
using Newtonsoft.Json;
using CrossIntelligence;
using Google.GenAI;



namespace KaiSeki;

public static class GeminiController
{
    private static string appSupDir = FileSystem.Current.AppDataDirectory + "/Application Support/";

    private static string urlGCP, urlSupabase, apiGemini, apiSupabase;
    private static JObject requestJson;
    public static JObject exampleJson { get; }

    public static bool UseGeminiAPI { get; set; }
    
    static GeminiController()
    {
        var rawPath = FileSystem.OpenAppPackageFileAsync("Keys.json").Result;
        var reader = new StreamReader(rawPath);
        var json = reader.ReadToEnd();
        var jObject = JObject.Parse(json);
        
        urlGCP = jObject.GetValue("urlGCP").ToString();
        urlSupabase = jObject.GetValue("urlSupabase").ToString();
        apiSupabase = jObject.GetValue("apiSupabase").ToString();
        
        exampleJson = jObject.GetValue("example").ToObject<JObject>();
        requestJson = jObject.GetValue("apiRequest").ToObject<JObject>();
        
        if(!File.Exists(appSupDir)) Directory.CreateDirectory(appSupDir);

        if(File.Exists(Path.Combine(appSupDir, "gemini.json")))
        {
            // SaveGemini();
            LoadGemini();
        }
        else
        {
            apiGemini = "";
            UseGeminiAPI = true;
        }
    }
    
    public static JObject GetExample() { return exampleJson; }
    public static string GetGeminiKey() { return apiGemini; }

    public static void SetGeminiKey(string key)
    {
        apiGemini = key; 
        SaveGemini();
    }
    
    public static void SaveGemini()
    {
        //serialize and save to file
        string json = JsonConvert.SerializeObject(new { apiGemini, UseGeminiAPI });
        File.WriteAllText(Path.Combine(appSupDir, "gemini.json"), json);
    }
    
    private static void LoadGemini()
    {
        string json = File.ReadAllText(Path.Combine(appSupDir, "gemini.json"));
        apiGemini = JObject.Parse(json).GetValue("apiGemini").ToString();
        UseGeminiAPI = JObject.Parse(json).GetValue("UseGeminiAPI").ToObject<bool>();
    }
    
    public static void DeleteGeminiKey()
    {
        SaveGemini();
    }
    
    public static void SetUseGeminiAPI(bool value)
    {
        UseGeminiAPI = value;
        SaveGemini();
    }
    
    public static async Task<string> AskApple(string question)
    {
        // string jsonRequestBody = $"{{ \"name\": \"{question}\" }}";
        string request = requestJson["systemInstruction"]["parts"][0]["text"] + "\n" + question;

        try
        {
            var session = new IntelligenceSession();
            var response = await session.RespondAsync(request);
            //replace '''json and '''
            response = response.Replace("```json", "").Replace("```", "").Replace("\n","");
            
            Console.WriteLine(response);
            Toast.Make(response).Show();
            return response;
        }
        catch (Exception ex)
        {
            Console.WriteLine(@"\tERROR {0}", ex.Message);
        }
        return null;
    }

    public static async Task<string> AskGemini(string question)
    {
        
        //  Gemini Developer API
        var client = new Client(apiKey: apiGemini);
        string request = requestJson["systemInstruction"]["parts"][0]["text"] + "\n" + question;

        // string apiUrl =
        //     "https://https://generativelanguage.googleapis.com/v1beta/models/gemini-flash-latest:generateContent?key=" + apiGemini;
        
        // requestJson["contents"][0]["parts"][0]["text"] = question;
        
        try
        {
            var response = await client.Models.GenerateContentAsync(
                model: "gemini-3.5-flash-lite", contents: request
            );
            // gemini-3.5-flash-lite Time taken: 8509.011ms
            // gemini-3.8-flash 
            Console.WriteLine(response.Candidates[0].Content.Parts[0].Text);
            return response.Candidates[0].Content.Parts[0].Text;
        }
        catch (Exception ex)
        {
            Console.WriteLine(@"\tERROR {0}", ex.Message);
        }
        
        // using (HttpClient client = new HttpClient())
        // {
        //     Uri uri = new Uri(string.Format(apiUrl, string.Empty));
        //     try
        //     {
        //         HttpResponseMessage response = await client.PostAsync(apiUrl, new StringContent(requestJson.ToString(), Encoding.UTF8, "application/json"));
        //         if (response.IsSuccessStatusCode)
        //         {
        //             string result = await response.Content.ReadAsStringAsync();
        //             JObject jObject = JObject.Parse(result);
        //             string output = (string)(jObject["candidates"][0]["content"]["parts"][0]["text"]);
        //             output = output.Replace("```json", "").Replace("```", "");
        //             return output;
        //         }
        //     }
        //     catch (Exception ex)
        //     {
        //         Console.WriteLine(@"\tERROR {0}", ex.Message);
        //     }
        // }

        return null;
    }

    public static Task<string> FixJson(string question)
    {
        if (string.IsNullOrWhiteSpace(question))
            return Task.FromResult(question);

        var repaired = RepairJsonDelimiters(question);
        if (IsJson(repaired))
            return Task.FromResult(repaired);

        // A common response from the model is an object body without its outer braces.
        var objectCandidate = RepairJsonDelimiters("{" + question + "}");
        if (IsJson(objectCandidate))
            return Task.FromResult(objectCandidate);

        // Also support a response containing an array body without its outer brackets.
        var arrayCandidate = RepairJsonDelimiters("[" + question + "]");
        if (IsJson(arrayCandidate))
            return Task.FromResult(arrayCandidate);

        var unwrappedCandidate = UnwrapRedundantOuterDelimiters(repaired);
        if (unwrappedCandidate != null)
            return Task.FromResult(unwrappedCandidate);

        return Task.FromResult(repaired);
    }

    private static string RepairJsonDelimiters(string json)
    {
        var result = new StringBuilder(json.Length + 8);
        var openDelimiters = new Stack<char>();
        var closingDelimiters = new Dictionary<char, char>
        {
            ['}'] = '{',
            [']'] = '['
        };
        var openingDelimiters = new Dictionary<char, char>
        {
            ['{'] = '}',
            ['['] = ']'
        };
        var inString = false;
        var escaped = false;

        foreach (var character in json)
        {
            if (inString)
            {
                result.Append(character);

                if (escaped)
                {
                    escaped = false;
                }
                else if (character == '\\')
                {
                    escaped = true;
                }
                else if (character == '"')
                {
                    inString = false;
                }

                continue;
            }

            if (character == '"')
            {
                inString = true;
                result.Append(character);
            }
            else if (openingDelimiters.ContainsKey(character))
            {
                openDelimiters.Push(character);
                result.Append(character);
            }
            else if (closingDelimiters.TryGetValue(character, out var matchingOpening))
            {
                if (openDelimiters.Count == 0)
                    continue;

                if (openDelimiters.Peek() != matchingOpening)
                {
                    // If another opening delimiter matches, close the missing
                    // delimiters before preserving this closing delimiter.
                    if (!openDelimiters.Contains(matchingOpening))
                        continue;

                    while (openDelimiters.Peek() != matchingOpening)
                    {
                        result.Append(openingDelimiters[openDelimiters.Pop()]);
                    }
                }

                openDelimiters.Pop();
                result.Append(character);
            }
            else
            {
                result.Append(character);
            }
        }

        while (openDelimiters.Count > 0)
            result.Append(openingDelimiters[openDelimiters.Pop()]);

        return result.ToString();
    }

    private static string? UnwrapRedundantOuterDelimiters(string json)
    {
        if (json.Length < 2)
            return null;

        var first = json[0];
        var last = json[^1];
        var matchingLast = first == '{' ? '}' : first == '[' ? ']' : '\0';

        if (last != matchingLast)
            return null;

        var inner = json[1..^1];
        return IsJson(inner) ? inner : null;
    }

    private static bool IsJson(string value)
    {
        try
        {
            JToken.Parse(value);
            return true;
        }
        catch (JsonReaderException)
        {
            return false;
        }
    }
}