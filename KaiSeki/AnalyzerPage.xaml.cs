using System;
using System.Threading.Tasks;
using CommunityToolkit.Maui.Alerts;
using KaiSeki.XAML;
// using MauiIcons.Core;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Devices;
using Newtonsoft.Json.Linq;

namespace KaiSeki;


public partial class AnalyzerPage
{
    public static AnalyzerPage Instance;
    private Task parsing;
    private JObject jObject;
    private DateTime timer;

    public AnalyzerPage()
    {
        InitializeComponent();
        NavigationPage.SetHasNavigationBar(this, false);
        this.Loaded += MainPage_Loaded;
        Appearing += AnalyzerPage_Appearing;
        
        // NavigationPage.SetHasNavigationBar(this, false);

        // SentenceView.IsVisible = false;
        
        // BuildSentencePanel(_geminiManager.GetExample());
    }

    private async void MainPage_Loaded(object sender, EventArgs e)
    {
        Instance = this;
        // SentenceView.BuildSentence(_geminiManager.GetExample());
    }

    private void AnalyzerPage_Appearing(object? sender, EventArgs e)
    {
        if (DeviceInfo.Platform == DevicePlatform.iOS)
        {
            GetClipboard(sender, e);
        }
    }

    public static void GetClipboardIfVisible()
    {
        if (Instance != null && AppShell.Instance?.CurrentPage == Instance)
        {
            Instance.GetClipboard(null, EventArgs.Empty);
        }
    }
    
    public async void GetClipboard(object? sender, EventArgs e)
    {
        string? clipboardText = await Clipboard.Default.GetTextAsync();
        if (clipboardText != SentenceEntry.Text)
        {
            SentenceEntry.Text = clipboardText;
            //activate keyboard on entry
            SentenceEntry.Focus();
            
            if (!string.IsNullOrEmpty(clipboardText) && clipboardText[0] == '{')
            {
                OnEntryCompleted(null, null);
            }
        }
    }
    
    private async void OnEntryCompleted(object? sender, EventArgs e)
    {
        // Navigation.PushAsync(new FixJsonPage("\"用心棒たちが見張ってると思ったら誰もいないな\": {\n  \"translation\": \"I thought the bodyguards were watching, but there's nobody there.\",\n  \"grammar\": \"This sentence is a combination of two clauses. The first clause \\\"用心棒たちが見張ってる\\\" is a declarative sentence with a subject \\\"用心棒たち\\\" and a verb \\\"見張ってる\\\". The second clause \\\"と思ったら誰もいないな\\\" is a conjunction phrase with a verb \\\"と思ったら\\\" and a subject \\\"誰も\\\", followed by a predicate \\\"いないな\\\". The conjunction phrase \\\"と思ったら\\\" is a sentence modifier that connects the two clauses, indicating a change of thought or realization.\",\n  \"phrases\": {\n    \"用心棒たちが見張ってる\": {\n      \"translation\": \"The bodyguards are watching.\",\n      \"grammar\": \"Declarative sentence, Subject + Verb. The subject \\\"用心棒たち\\\" is a noun phrase consisting of the noun \\\"用心棒\\\" and the plural marker \\\"たち\\\". The verb \\\"見張ってる\\\" is in the te-form, indicating continuous action.\",\n      \"words\": {\n        \"用心棒\": {\n          \"definition\": \"bodyguard\",\n          \"furigana\": \"ようじんぼう\",\n          \"original_form\": \"用心棒\",\n          \"type\": \"noun\",\n          \"grammar\": \"Noun, subject of the sentence\"\n        },\n        \"たち\": {\n          \"definition\": \"plural marker\",\n          \"furigana\": \"たち\",\n          \"original_form\": \"たち\",\n          \"type\": \"particle\",\n          \"grammar\": \"Plural marker, attached to the noun \\\"用心棒\\\"\"\n        },\n        \"見張る\": {\n          \"definition\": \"to watch over, to keep an eye on\",\n          \"furigana\": \"みはる\",\n          \"original_form\": \"見張る\",\n          \"type\": \"verb\",\n          \"grammar\": \"Verb, in the te-form, indicating continuous action\"\n        }\n      }\n    },\n    \"と思ったら\": {\n      \"translation\": \"but then I realized\",\n      \"grammar\": \"Conjunction phrase, indicating a change of thought or realization. It connects the two clauses in the sentence, expressing a shift in the speaker's understanding.\",\n      \"words\": {\n        \"と思ったら\": {\n          \"definition\": \"but then I realized\",\n          \"furigana\": \"と  おもったら\",\n          \"original_form\": \"思う\",\n          \"type\": \"verb\",\n          \"grammar\": \"Verb \\\"思う\\\" in the te-form + particle \\\"たら\\\" indicating a change of thought\"\n        }\n      }\n    },\n    \"誰もいないな\": {\n      \"translation\": \"There's nobody there.\",\n      \"grammar\": \"Declarative sentence, Subject + Predicate. The subject \\\"誰も\\\" is a pronoun meaning \\\"nobody\\\". The predicate \\\"いないな\\\" is a negative form of the verb \\\"いる\\\", indicating absence. The particle \\\"な\\\" is a sentence-ending particle used for casual speech.\",\n      \"words\": {\n        \"誰も\": {\n          \"definition\": \"nobody\",\n          \"furigana\": \"だれも\",\n          \"original_form\": \"誰も\",\n          \"type\": \"pronoun\",\n          \"grammar\": \"Pronoun, subject of the sentence\"\n        },\n        \"いない\": {\n          \"definition\": \"to be not\",\n          \"furigana\": \"いない\",\n          \"original_form\": \"いる\",\n          \"type\": \"verb\",\n          \"grammar\": \"Verb \\\"いる\\\" in the negative form, indicating absence\"\n        },\n        \"な\": {\n          \"definition\": \"sentence-ending particle\",\n          \"furigana\": \"な\",\n          \"original_form\": \"な\",\n          \"type\": \"particle\",\n          \"grammar\": \"Sentence-ending particle, used in casual speech\"\n        }\n      }\n    }\n  }\n"));
        // return;
        
        SentenceEntry.Unfocus();
        if(SentenceEntry.Text == "" || SentenceEntry.Text == null)
        {
            // SentenceEntry.Text = "カイセキは、日本語の解析します。";
            SentenceEntry.Text = "日本語の解析します。";
        }
        
        //null of empty
        if(GeminiController.UseGeminiAPI && GeminiController.GetGeminiKey()=="")
        {
            bool publicKey = await DisplayAlert("Gemini API Key", "The public API key is available for everyone to use, but it is slow and the number of requests might be limited. Would you like to use your own Gemini API key (Free tier available on Google's website)? You can change this preference in settings.", "No, I'll use the public key", "Yes, I'd like to use my own key");
            
            //go to tab SettingsPage
            if (!publicKey)
            {
                AppShell.Instance.SetTab(2);
                return;
            }
            GeminiController.SetUseGeminiAPI(false);
        }
        
        Indicator.IsVisible = true;
        Indicator.IsRunning = true;
        LabelScroll.IsVisible = false;
        // SentenceView.IsVisible = false;
        SentenceView.Clear();

        string result;
        if (SentenceEntry.Text[0] == '{') result = SentenceEntry.Text;
        else if(GeminiController.UseGeminiAPI==false) result = await GeminiController.AskApple(SentenceEntry.Text);
        else result = await GeminiController.AskGemini(SentenceEntry.Text);
        
        Indicator.IsVisible = false;
        jObject = null;
        
        try{
            jObject = JSONParse(result);
            // SentenceView.IsVisible = true;
            SentenceView.BuildSentence(jObject);
        }
        catch (Exception ex)
        {
            SmallLabel.Text = "Fixing...\n" + ex.Message + "\n" + result;
            LabelScroll.IsVisible = true;
            Indicator.IsVisible = true;

            result = await GeminiController.FixJson(result);
            result = result.Replace("```json", "").Replace("```", "").Replace("\n","");

            // else result = await GeminiController.AskGemini(SentenceEntry.Text);
            
            Indicator.IsVisible = false;
            LabelScroll.IsVisible = false;
                
            jObject = null;
            try
            {
                jObject = JSONParse(result);
                // SentenceView.IsVisible = true;
                SentenceView.BuildSentence(jObject);
            }
            catch (Exception exception)
            {
                LabelScroll.IsVisible = true;
                SmallLabel.Text = "Failed \n" + exception.Message + "\n" + result;
                
                bool ask = await DisplayAlert("Fixer", "Would you like to manually fix the error?", "Yes", "No");
                if(ask && result!=null) Navigation.PushAsync(new FixJsonPage(result));
            }
        }
    }
    
    public void BuildSentence(JObject jObject)
    {
        Indicator.IsVisible = false;
        LabelScroll.IsVisible = false;
        SentenceView.BuildSentence(jObject);
    }

    JObject JSONParse(string result)
    {
        JObject jObject = null;
        try
        {
            jObject = JObject.Parse(result);
        }
        catch (Exception exception)
        {
            result += "}";
            try
            {
                jObject = JObject.Parse(result);
            }
            catch (Exception e)
            {
                //minus last two characters
                result = result.Substring(0, result.Length - 2);
                jObject = JObject.Parse(result);
            }
        }

        return jObject;
    }

    private void SwipeGestureRecognizer_OnSwiped(object? sender, SwipedEventArgs e)
    {
        SentenceEntry.Unfocus();
    }
}
