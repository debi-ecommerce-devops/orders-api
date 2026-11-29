// Initialize eCommerceOrders database and Orders collection idempotently
const targetDb = db.getSiblingDB("eCommerceOrders");

const orders = [
    {
        "_id": "4d9b6010-48e6-4a0e-bd4e-461c85c32c1d",
        "UserID": "c32f8b42-60e6-4c02-90a7-9143ab37189f",
        "OrderDate": ISODate("2025-10-20T08:00:00Z"),
        "TotalBill": NumberDecimal("2799.98"),
        "OrderItems": [
            { "ProductID": "1a9df78b-3f46-4c3d-9f2a-1b9f69292a77", "UnitPrice": NumberDecimal("1299.99"), "Quantity": 1, "TotalPrice": NumberDecimal("1299.99") },
            { "ProductID": "2c8e8e7c-97a3-4b11-9a1b-4dbe681cfe17", "UnitPrice": NumberDecimal("1499.99"), "Quantity": 1, "TotalPrice": NumberDecimal("1499.99") }
        ]
    },
    {
        "_id": "62c2fb9c-b36e-497e-b0b7-f07c6c3c22b2",
        "UserID": "8ff22c7d-18c7-4ef0-a0ac-988ecb2ac7f5",
        "OrderDate": ISODate("2025-10-21T09:00:00Z"),
        "TotalBill": NumberDecimal("969.95"),
        "OrderItems": [
            { "ProductID": "3f3e8b3a-4a50-4cd0-8d8e-1e178ae2cfc1", "UnitPrice": NumberDecimal("249.99"), "Quantity": 1, "TotalPrice": NumberDecimal("249.99") },
            { "ProductID": "4c9b6f71-6c5d-485f-8db2-58011a236b63", "UnitPrice": NumberDecimal("179.99"), "Quantity": 4, "TotalPrice": NumberDecimal("719.96") }
        ]
    },
    {
        "_id": "e3f6d6b7-bc84-48e3-8d22-961e1e084f0e",
        "UserID": "8ff22c7d-18c7-4ef0-a0ac-988ecb2ac7f5",
        "OrderDate": ISODate("2025-10-22T10:00:00Z"),
        "TotalBill": NumberDecimal("5499.88"),
        "OrderItems": [
            { "ProductID": "3f3e8b3a-4a50-4cd0-8d8e-1e178ae2cfc1", "UnitPrice": NumberDecimal("249.99"), "Quantity": 10, "TotalPrice": NumberDecimal("2499.90") },
            { "ProductID": "2c8e8e7c-97a3-4b11-9a1b-4dbe681cfe17", "UnitPrice": NumberDecimal("1499.99"), "Quantity": 2, "TotalPrice": NumberDecimal("2999.98") }
        ]
    },
    {
        "_id": "e2a3ff6b-ba0e-463e-bc07-aa4421317a53",
        "UserID": "c32f8b42-60e6-4c02-90a7-9143ab37189f",
        "OrderDate": ISODate("2025-03-01T17:00:00Z"),
        "TotalBill": NumberDecimal("6529.89"),
        "OrderItems": [
            { "ProductID": "5d7e36bf-65c3-4a71-bf97-740d561d8b65", "UnitPrice": NumberDecimal("1999.99"), "Quantity": 3, "TotalPrice": NumberDecimal("5999.97") },
            { "ProductID": "6a14f510-72c1-42c8-9a5a-8ef8f3f45a0d", "UnitPrice": NumberDecimal("49.99"), "Quantity": 7, "TotalPrice": NumberDecimal("349.93") },
            { "ProductID": "4c9b6f71-6c5d-485f-8db2-58011a236b63", "UnitPrice": NumberDecimal("179.99"), "Quantity": 1, "TotalPrice": NumberDecimal("179.99") }
        ]
    }
];

orders.forEach(order => {
    targetDb.Orders.replaceOne({ _id: order._id }, order, { upsert: true });
});
