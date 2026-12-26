using Nimbo.Core;
using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Nimbo.Publishing;

public static class Exchange
{
    static string E(string s)=>WebUtility.HtmlEncode(s);
    static readonly UTF8Encoding Utf8=new(false);
    static void Put(ZipArchive zip,string name,string text,bool plain=false)
    {
        using var stream=zip.CreateEntry(name,plain?CompressionLevel.NoCompression:CompressionLevel.Optimal).Open();
        stream.Write(Utf8.GetBytes(text));
    }

    static string Body(Chapter c)
    {
        var text=Illustrations.Marker().Replace(c.PlainText,m=>{
            int.TryParse(m.Groups[1].Value,out var n);
            return c.ImageCaptions.GetValueOrDefault(n-1,"");
        });
        return string.Join("\n",new[]{c.Kicker,c.Byline,text.Replace("[[Página]]","\n").Replace("[[Índice]]",""),c.Detail,c.Summary}
            .Concat(c.Entries.Select(e=>string.Join("\n",new[]{e.Heading,e.Organization,e.Period,e.Description}.Where(s=>s!=""))))
            .Where(s=>!string.IsNullOrWhiteSpace(s)));
    }

    public static void Write(Work w,string path,string media,string extension)
    {
        var sections=WorldModel.Ordered(w).ToList();
        if(extension is "md" or "txt")
        {
            var md=extension=="md";
            File.WriteAllText(path,(md?"# ":"")+w.Title+"\n\n"+string.Join("\n\n",sections.Select(c=>
                (md?"## ":"")+c.Title+"\n\n"+Body(c))),Utf8); return;
        }
        if(extension=="html"){File.WriteAllText(path,WebBook(w,sections,media,null),Utf8);return;}
        using var zip=ZipFile.Open(path,ZipArchiveMode.Create);
        if(extension=="epub")
        {
            Put(zip,"mimetype","application/epub+zip",true);
            Put(zip,"META-INF/container.xml","""<container version="1.0" xmlns="urn:oasis:names:tc:opendocument:xmlns:container"><rootfiles><rootfile full-path="book.opf" media-type="application/oebps-package+xml"/></rootfiles></container>""");
            var assets=new Dictionary<string,string>();
            Put(zip,"book.xhtml",WebBook(w,sections,media,assets));
            var manifest=new StringBuilder();
            foreach(var (key,href) in assets)
            {
                zip.CreateEntryFromFile(Path.Combine(media,key),href);
                manifest.Append($"<item id=\"i{manifest.Length}\" href=\"{href}\" media-type=\"image/{(key.EndsWith(".png")?"png":"jpeg")}\"/>");
            }
            Put(zip,"book.opf",$"""
                <package xmlns="http://www.idpf.org/2007/opf" version="3.0" unique-identifier="uid">
                <metadata xmlns:dc="http://purl.org/dc/elements/1.1/">
                <dc:identifier id="uid">urn:uuid:{Guid.NewGuid()}</dc:identifier><dc:title>{E(w.Title)}</dc:title>
                <dc:language>es</dc:language><dc:creator>{E(w.Author)}</dc:creator>
                <meta property="dcterms:modified">{DateTime.UtcNow:yyyy-MM-ddTHH:mm:ssZ}</meta></metadata>
                <manifest><item id="body" href="book.xhtml" media-type="application/xhtml+xml" properties="nav"/>{manifest}</manifest>
                <spine><itemref idref="body"/></spine></package>
                """);
            return;
        }
        var docx=extension=="docx";
        if(!docx && extension!="odt")throw new InvalidDataException("Formato no compatible.");
        var content=new StringBuilder();
        void Paragraph(string value,int level)
        {
            if(docx)
            {
                var style=level==0?"":$"<w:pPr><w:pStyle w:val=\"Heading{level}\"/><w:outlineLvl w:val=\"{level-1}\"/></w:pPr>";
                content.Append($"<w:p>{style}<w:r><w:t xml:space=\"preserve\">{E(value)}</w:t></w:r></w:p>");
            }
            else content.Append(level==0?$"<text:p>{E(value)}</text:p>":$"<text:h text:outline-level=\"{level}\">{E(value)}</text:h>");
        }
        Paragraph(w.Title,1);
        foreach(var c in sections)
        {
            Paragraph(c.Title,2);
            foreach(var line in Body(c).ReplaceLineEndings("\n").Split('\n')) Paragraph(line,0);
        }
        if(docx)
        {
            Put(zip,"[Content_Types].xml","""<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/><Override PartName="/word/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml"/></Types>""");
            Put(zip,"_rels/.rels","""<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/></Relationships>""");
            Put(zip,"word/_rels/document.xml.rels","""<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/></Relationships>""");
            Put(zip,"word/styles.xml","""<w:styles xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:style w:type="paragraph" w:styleId="Heading1"><w:name w:val="heading 1"/><w:rPr><w:b/><w:sz w:val="36"/></w:rPr></w:style><w:style w:type="paragraph" w:styleId="Heading2"><w:name w:val="heading 2"/><w:rPr><w:b/><w:sz w:val="28"/></w:rPr></w:style></w:styles>""");
            Put(zip,"word/document.xml",$"""<w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:body>{content}<w:sectPr/></w:body></w:document>""");
        }
        else
        {
            Put(zip,"mimetype","application/vnd.oasis.opendocument.text",true);
            Put(zip,"META-INF/manifest.xml","""<manifest:manifest xmlns:manifest="urn:oasis:names:tc:opendocument:xmlns:manifest:1.0" manifest:version="1.2"><manifest:file-entry manifest:full-path="/" manifest:media-type="application/vnd.oasis.opendocument.text"/><manifest:file-entry manifest:full-path="content.xml" manifest:media-type="text/xml"/></manifest:manifest>""");
            Put(zip,"content.xml",$"""<office:document-content xmlns:office="urn:oasis:names:tc:opendocument:xmlns:office:1.0" xmlns:text="urn:oasis:names:tc:opendocument:xmlns:text:1.0" office:version="1.2"><office:body><office:text>{content}</office:text></office:body></office:document-content>""");
        }
    }

    static string WebBook(Work w,List<Chapter> sections,string media,Dictionary<string,string>? assets)
    {
        var color=Regex.IsMatch(w.CoverColor,"^#[a-fA-F0-9]{6}$")?w.CoverColor:"#315F65";
        var s=new StringBuilder($$"""
            <!DOCTYPE html><html lang="es" xmlns="http://www.w3.org/1999/xhtml" xmlns:epub="http://www.idpf.org/2007/ops">
            <head><title>{{E(w.Title)}}</title><meta charset="utf-8"/><style>
            body{max-width:42em;margin:2em auto;padding:0 1em;font:1.1em/1.65 Georgia,serif}
            h1,h2,a{color: {{color}} }img{max-width:100%}section{break-before:page}
            </style></head><body>
            """);
        void Image(string key,string caption)
        {
            if(key=="" || key!=Path.GetFileName(key))return;
            var file=Path.Combine(media,key);
            string src;
            if(assets==null)src="data:image/"+(key.EndsWith(".png")?"png":"jpeg")+";base64,"+Convert.ToBase64String(File.ReadAllBytes(file));
            else {assets.TryAdd(key,"media/"+key);src=assets[key];}
            s.Append($"<figure><img src=\"{E(src)}\" alt=\"{E(caption)}\"/><figcaption>{E(caption)}</figcaption></figure>");
        }
        Image(w.CoverImage,"Portada");
        s.Append($"<h1>{E(w.Title)}</h1><p>{E(w.Author)}</p><nav epub:type=\"toc\"><ol>");
        for(int i=0;i<sections.Count;i++)s.Append($"<li><a href=\"#c{i}\">{E(sections[i].Title)}</a></li>");
        s.Append("</ol></nav>");
        for(int i=0;i<sections.Count;i++)
        {
            var c=sections[i];
            s.Append($"<section id=\"c{i}\"><h2>{E(c.Title)}</h2>");
            foreach(var line in Body(c).Split('\n'))s.Append($"<p>{E(line)}</p>");
            for(int j=0;j<c.Images.Count;j++)Image(c.Images[j],c.ImageCaptions.GetValueOrDefault(j,""));
            s.Append("</section>");
        }
        return s.Append("</body></html>").ToString();
    }

    public static Work Read(string path)
    {
        var ext=Path.GetExtension(path).ToLowerInvariant();
        var w=Format.All.First(f=>f.Name=="Documento").Create(Path.GetFileNameWithoutExtension(path));
        w.Chapters.Clear();
        var lines=new List<string>();
        void Flush()
        {
            if(w.Chapters.Count==0)w.Chapters.Add(new Chapter{Title="Contenido"});
            w.Chapters[^1].PlainText=string.Join("\n",lines).Trim('\n');lines.Clear();
        }
        void Add(string line,int level)
        {
            if(level==1 && w.Chapters.Count==0 && lines.Count==0 && !string.IsNullOrWhiteSpace(line)){w.Title=line;lines.Add("");return;}
            if(level>0)
            {
                if(w.Chapters.Count>0 || lines.Any(l=>!string.IsNullOrWhiteSpace(l)))Flush();
                lines.Clear();w.Chapters.Add(new Chapter{Title=line,Order=w.Chapters.Count});
            }
            else lines.Add(line);
        }
        if(ext is ".docx" or ".odt")
        {
            using var zip=ZipFile.OpenRead(path);
            bool word=ext==".docx";
            var part=zip.GetEntry(word?"word/document.xml":"content.xml")??throw new InvalidDataException("Documento incompleto.");
            using var stream=part.Open();
            using var xml=XmlReader.Create(stream,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=32000000});
            var doc=XDocument.Load(xml,LoadOptions.PreserveWhitespace);
            foreach(var p in doc.Descendants().Where(e=>e.Name.LocalName is "h" or "p"))
            {
                var style=p.Descendants().FirstOrDefault(e=>e.Name.LocalName=="pStyle")?.Attributes().FirstOrDefault(a=>a.Name.LocalName=="val")?.Value;
                var level=word ? style switch {"Heading1" or "Title"=>1,"Heading2" or "Heading3"=>2,_=>0} :
                    p.Name.LocalName=="h"?(p.Attributes().Any(a=>a.Name.LocalName=="outline-level"&&a.Value=="1")?1:2):0;
                Add(word?string.Concat(p.Descendants().Select(n=>n.Name.LocalName switch{"t"=>n.Value,"br"=>"\n","tab"=>"\t",_=>""})):p.Value,level);
            }
        }
        else
        {
            if(new FileInfo(path).Length>64000000)throw new InvalidDataException("El texto supera 64 MB.");
            var text=File.ReadAllText(path);
            if(ext is ".html" or ".htm")
            {
                string Replace(string pattern,string replacement)=>Regex.Replace(text,pattern,replacement,RegexOptions.IgnoreCase|RegexOptions.Singleline,TimeSpan.FromSeconds(3));
                text=Replace(@"<(script|style|head|nav)\b[^>]*>.*?</\1\s*>","");
                text=Replace(@"<h1\b[^>]*>","\n# ");text=Replace(@"<h[2-6]\b[^>]*>","\n## ");
                text=Replace(@"<br\b[^>]*>|</(p|li|div|h[1-6])>","\n");
                text=WebUtility.HtmlDecode(Replace("<[^>]+>","")).Trim();
            }
            foreach(var line in text.ReplaceLineEndings("\n").Split('\n'))
            {
                var level=ext==".txt"?0:line.StartsWith("## ")?2:line.StartsWith("# ")?1:0;
                Add(level==0?line:line[(level+1)..],level);
            }
        }
        Flush();return w;
    }
}
