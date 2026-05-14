using MediSynora.Models;

namespace MediSynora.ViewModels;

public class InvoiceViewModel
{
    public List<Invoice> Invoices { get; set; } = new();
    public decimal TotalAmount { get; set; }
    public decimal TotalInsured { get; set; }
}