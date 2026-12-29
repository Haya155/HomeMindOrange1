using System.ComponentModel.DataAnnotations;
namespace HomeMindOrange1.Models;
public class SubscriptionTransaction {
 public Guid Id {get;set;}
 [MaxLength(450)] public string UserId {get;set;} = "";
 [MaxLength(40)] public string Kind {get;set;} = "";
 public int TargetId {get;set;}
 public decimal Amount {get;set;}
 public decimal? AmountUsd {get;set;}
 public DateTime CreatedAt {get;set;}
 public string State {get;set;} = "Pending";
 public string? MessageId {get;set;}
 public bool SecurityAlert {get;set;}
}
