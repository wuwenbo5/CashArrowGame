using System;
using Newtonsoft.Json.Linq;

namespace ArrowReplica {
 public sealed class ApiRequestError {
  public string Endpoint{get;private set;}
  public long HttpStatus{get;private set;}
  public int? BusinessCode{get;private set;}
  public string UserMessage{get;private set;}
  public const string GenericMessage="Please check your network and try again.";
  public static ApiRequestError Generic(string endpoint=""){return new ApiRequestError{Endpoint=endpoint??"",UserMessage=GenericMessage};}
  public static ApiRequestError FromResponse(string endpoint,long httpStatus,string body,string transportError=null){
   var result=Generic(endpoint);result.HttpStatus=httpStatus;
   // HTTP errors, timeouts and malformed responses never become user-facing server text.
   if(httpStatus!=200||!string.IsNullOrEmpty(transportError)||string.IsNullOrWhiteSpace(body)||body.Length>1024*1024)return result;
   try{
    var json=JObject.Parse(body);var code=json["code"];
    if(code?.Type!=JTokenType.Integer)return result;
    result.BusinessCode=code.Value<int>();
    // ArrowTrek CashWait: only game-order/submit business 4011 may display message.
    if(endpoint!="game-order/submit"||result.BusinessCode!=4011||json["message"]?.Type!=JTokenType.String)return result;
    string message=json["message"].Value<string>().Trim();
    if(string.IsNullOrWhiteSpace(message)||message.Length>500)return result;
    foreach(char ch in message)if(char.IsControl(ch)&&ch!='\n'&&ch!='\r'&&ch!='\t')return result;
    result.UserMessage=message;
   }catch(Exception){ }
   return result;
  }
 }
}
