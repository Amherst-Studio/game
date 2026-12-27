using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Amherst.Activities {
    public sealed class BookError:Exception{public BookError(string message):base(message){}}
    public sealed class Json {
        public Dictionary<string,Json> Map;public List<Json> List;public string Text;public double Number;public bool Truth;public int Line;
        public bool IsNumber,IsTruth;
        public Json this[string key]=>Map!=null&&Map.TryGetValue(key,out var v)?v:null;

        internal static JToken Parse(string source){
            using var input=new StringReader(source.TrimStart('\uFEFF'));
            using var reader=new JsonTextReader(input){DateParseHandling=DateParseHandling.None,MaxDepth=40};
            var root=JToken.Load(reader,new JsonLoadSettings{
                DuplicatePropertyNameHandling=DuplicatePropertyNameHandling.Error,
                LineInfoHandling=LineInfoHandling.Load
            });
            while(reader.Read())if(reader.TokenType!=JsonToken.Comment)
                throw new JsonReaderException("Unexpected content after the document.");
            return root;
        }

        public static Json Read(string source,string file){
            // Keep source locations for the book's schema and cross-reference diagnostics.
            Json Value(JToken token){
                var v=new Json{Line=((IJsonLineInfo)token).LineNumber};
                switch(token.Type){
                    case JTokenType.Object:
                        v.Map=new Dictionary<string,Json>();
                        foreach(var p in ((JObject)token).Properties())v.Map.Add(p.Name,Value(p.Value));
                        break;
                    case JTokenType.Array:
                        v.List=new List<Json>();
                        foreach(var item in token)v.List.Add(Value(item));
                        break;
                    case JTokenType.String:v.Text=(string)token;break;
                    case JTokenType.Boolean:v.IsTruth=true;v.Truth=(bool)token;break;
                    case JTokenType.Integer:
                    case JTokenType.Float:
                        v.Number=(double)token;
                        if(double.IsNaN(v.Number)||double.IsInfinity(v.Number))
                            throw new BookError(file+" line "+v.Line+": expected a finite number");
                        v.IsNumber=true;
                        break;
                    case JTokenType.Null:break;
                    default:throw new BookError(file+" line "+v.Line+": unexpected "+token.Type);
                }
                return v;
            }
            try{return Value(Parse(source));}
            catch(JsonReaderException e){throw new BookError(file+" line "+e.LineNumber+": "+e.Message);}
        }
    }
}
