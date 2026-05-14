-- Seed data for BankApp demo
INSERT INTO accounts (id, customer_id, currency, available_balance)
VALUES
('acc_demo_bob_01', 'cust_demo_01', 'BOB', 50000.00),
('acc_demo_usd_01', 'cust_demo_01', 'USD', 10000.00)
ON DUPLICATE KEY UPDATE id=id;

INSERT INTO beneficiaries (id, customer_id, alias, bank_code, account_number, currency, is_active)
VALUES
('ben_demo_01','cust_demo_01','Juan Perez','BISA','1234567890','BOB', TRUE),
('ben_demo_02','cust_demo_01','Maria Gomez','BNB','9876543210','USD', TRUE)
ON DUPLICATE KEY UPDATE id=id;
