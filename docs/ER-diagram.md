# PeakPrints — Entity Relationship Diagram

```mermaid
erDiagram
    ApplicationUser ||--o| CustomerProfile : has
    ApplicationUser ||--o{ Address : has
    ApplicationUser ||--o| Cart : has
    ApplicationUser ||--o{ Order : places
    ApplicationUser ||--o{ Review : writes
    Category ||--o{ Product : contains
    Cart ||--|{ CartItem : contains
    Product ||--o{ CartItem : "added as"
    Order ||--|{ OrderItem : contains
    Product ||--o{ OrderItem : "ordered as"
    Order ||--|| Payment : has
    Order }o--|| Address : "delivered to"
    Product ||--o{ Review : receives

    ApplicationUser {
        string Id PK
        string Email
        string FullName
        bool IsBlocked
    }
    Category {
        int Id PK
        string Name UK "unique"
        string Description
    }
    Product {
        int Id PK
        string Name
        string Description
        string Size
        decimal Price
        int Stock
        bool IsAvailable
        string ImageUrl
        int CategoryId FK
    }
    Address {
        int Id PK
        string UserId FK
        string FullName
        string PhoneNumber
        string Line1
        string City
        string Province
    }
    Cart {
        int Id PK
        string UserId FK "unique"
    }
    CartItem {
        int Id PK
        int CartId FK
        int ProductId FK
        int Quantity
    }
    Order {
        int Id PK
        string OrderNumber UK
        string UserId FK
        int AddressId FK
        string Status "Pending..Delivered, Cancelled"
        decimal Subtotal
        decimal DeliveryFee
        decimal Total
        bool StockRestored
    }
    OrderItem {
        int Id PK
        int OrderId FK
        int ProductId FK
        string ProductName "copied at purchase"
        decimal UnitPrice "copied at purchase"
        int Quantity
    }
    Payment {
        int Id PK
        int OrderId FK "unique"
        string Method "Cash on Delivery"
        string Status "Pending, Paid, Cancelled"
        decimal Amount
    }
    Review {
        int Id PK
        int ProductId FK
        string UserId FK
        int Rating "1-5"
        string Comment
        bool IsHidden
    }
```

Notes: a category cannot be deleted while it has products (restrict delete).
OrderItem copies the product name and unit price at purchase time so later
price changes never rewrite order history. One review per customer per product.
