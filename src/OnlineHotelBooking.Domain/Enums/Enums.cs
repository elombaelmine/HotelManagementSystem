namespace OnlineHotelBooking.Domain.Enums;

public enum UserStatus { Active, Locked, Disabled }

public enum HotelStatus { Active, Inactive, Suspended }

public enum RoomStatus { Available, Occupied, Cleaning, OutOfService }

public enum ReservationStatus { Pending, Confirmed, CheckedIn, CheckedOut, Cancelled }

public enum PaymentStatus { Pending, Successful, Failed, Refunded }

public enum PaymentMethod { Cash, CreditCard, MobileMoney, BankTransfer }
