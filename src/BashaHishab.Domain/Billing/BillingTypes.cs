namespace BashaHishab.Domain.Billing;

public enum ChargeType { Rent, Electricity, Water, Service, Other }
public enum BillPaymentState { Unpaid, PartiallyPaid, Paid }
public enum BillDueState { NotOverdue, Overdue }
