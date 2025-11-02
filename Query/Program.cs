using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Text.Json;
using System.Threading.Tasks;

// HtmlElement Class
public class HtmlElement
{
    public string Id { get; set; }
    public string Name { get; set; }
    public List<string> Attributes { get; set; } = new List<string>();
    public List<string> Classes { get; set; } = new List<string>();
    public string InnerHtml { get; set; }
    public HtmlElement Parent { get; set; }
    public List<HtmlElement> Children { get; set; } = new List<HtmlElement>();

    public IEnumerable<HtmlElement> Descendants()
    {
        Queue<HtmlElement> queue = new Queue<HtmlElement>();
        queue.Enqueue(this);

        while (queue.Count > 0)
        {
            HtmlElement current = queue.Dequeue();
            yield return current;

            foreach (var child in current.Children)
            {
                queue.Enqueue(child);
            }
        }
    }

    public IEnumerable<HtmlElement> Ancestors()
    {
        HtmlElement current = this.Parent;
        while (current != null)
        {
            yield return current;
            current = current.Parent;
        }
    }
}

// HtmlHelper Singleton Class
public class HtmlHelper
{
    private static HtmlHelper _instance;
    public string[] AllTags { get; private set; }
    public string[] SelfClosingTags { get; private set; }

    private HtmlHelper()
    {
        AllTags = JsonSerializer.Deserialize<string[]>(File.ReadAllText("all_tags.json"));
        SelfClosingTags = JsonSerializer.Deserialize<string[]>(File.ReadAllText("self_closing_tags.json"));
    }

    public static HtmlHelper Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = new HtmlHelper();
            }
            return _instance;
        }
    }
}

// Selector Class
public class Selector
{
    public string TagName { get; set; }
    public string Id { get; set; }
    public List<string> Classes { get; set; } = new List<string>();
    public Selector Parent { get; set; }
    public Selector Child { get; set; }

    public static Selector Parse(string query)
    {
        string[] parts = query.Split(' ');
        Selector root = new Selector();
        Selector current = root;

        foreach (var part in parts)
        {
            string[] subParts = part.Split(new[] { '#', '.' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var subPart in subParts)
            {
                if (part.StartsWith("#")) current.Id = subPart;
                else if (part.StartsWith(".")) current.Classes.Add(subPart);
                else if (HtmlHelper.Instance.AllTags.Contains(subPart)) current.TagName = subPart;
            }

            current.Child = new Selector();
            current.Child.Parent = current;
            current = current.Child;
        }

        return root;
    }
}

// Html Query Extensions
public static class HtmlQueryExtensions
{
    public static IEnumerable<HtmlElement> Find(this HtmlElement element, Selector selector)
    {
        HashSet<HtmlElement> results = new HashSet<HtmlElement>();
        FindRecursive(element, selector, results);
        return results;
    }

    private static void FindRecursive(HtmlElement element, Selector selector, HashSet<HtmlElement> results)
    {
        var descendants = element.Descendants();
        var filtered = descendants.Where(e => MatchesSelector(e, selector));

        if (selector.Child == null)
        {
            foreach (var match in filtered)
            {
                results.Add(match);
            }
        }
        else
        {
            foreach (var match in filtered)
            {
                FindRecursive(match, selector.Child, results);
            }
        }
    }

    private static bool MatchesSelector(HtmlElement element, Selector selector)
    {
        bool matchesTag = string.IsNullOrEmpty(selector.TagName) || element.Name == selector.TagName;
        bool matchesId = string.IsNullOrEmpty(selector.Id) || element.Id == selector.Id;
        bool matchesClasses = !selector.Classes.Except(element.Classes).Any();

        return matchesTag && matchesId && matchesClasses;
    }
}

// HtmlLoader Class
public class HtmlLoader
{
    public async Task<string> Load(string url)
    {
        HttpClient client = new HttpClient();
        var response = await client.GetAsync(url);
        var html = await response.Content.ReadAsStringAsync();
        return html;
    }
}

// Example Usage
public class Program
{
    public static async Task Main(string[] args)
    {
        HtmlLoader loader = new HtmlLoader();
        string htmlContent = await loader.Load("http://example.com");

        // Assuming parsing logic is implemented to convert HTML string to HtmlElement tree
        HtmlElement rootElement = ParseHtmlToElementTree(htmlContent);

        Selector selector = Selector.Parse("div#mydiv.class-name");
        IEnumerable<HtmlElement> results = rootElement.Find(selector);

        foreach (var element in results)
        {
            Console.WriteLine($"Found element: {element.Name} with ID: {element.Id}");
        }
    }

    private static HtmlElement ParseHtmlToElementTree(string html)
    {
        // Simplified example, real implementation would require proper HTML parsing
        // This is a placeholder
        return new HtmlElement { Name = "div", Id = "mydiv", Classes = new List<string> { "class-name" } };
    }
}
