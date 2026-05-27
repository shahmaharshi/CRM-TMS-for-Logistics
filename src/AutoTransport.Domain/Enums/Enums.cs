namespace AutoTransport.Domain.Enums;

public enum LeadStatus { New, Contacted, Quoted, Converted, Lost }
public enum LeadSource { Website, Phone, Referral, Email, SocialMedia, Other }
public enum OrderStatus { Pending, Signed, Confirmed, InTransit, Delivered, Cancelled }
public enum DispatchStatus { Assigned, PickedUp, InTransit, Delivered, Cancelled }
public enum UserRole { Admin, Dispatcher, SalesRep, Driver }
public enum InvoiceStatus { Pending, Sent, Paid, Overdue, Cancelled }
public enum VehicleType { Sedan, SUV, Truck, Van, Motorcycle, Boat, RV, Classic, Other }
