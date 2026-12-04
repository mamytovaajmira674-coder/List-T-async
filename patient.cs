 public class Patient
{
    public int Ticket {get; set;}
    public string Name {get;set;} ="";
    public string? Phone {get; set;}
    public bool IsPriority {get; set;}
    
    // НОВЫЕ ПОЛЯ:
    public string Pin { get; set; } = "";
    public string OmsPolicy { get; set; } = "";
    public string MedCardNumber { get; set; } = "";

     public DateTime AddedAt { get; set; } = DateTime.Now; // <--- Время постановки в очередь

     public bool HasOms { get; set; } = true;//bag

}