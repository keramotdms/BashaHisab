namespace BashaHishab.Domain.Accounts;

public enum AccountRole { Admin, Landlord, Tenant }
public enum AccountApproval { PendingApproval, Approved }

// Internal authoritative account snapshot; never bind this from a client request.
public sealed record BusinessActor(string UserId, AccountRole Role, AccountApproval Approval, bool IsEnabled);
