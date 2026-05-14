-- Schema for BankApp demo (MySQL 8)

CREATE TABLE IF NOT EXISTS accounts (
  id VARCHAR(36) PRIMARY KEY,
  customer_id VARCHAR(100) NOT NULL,
  currency VARCHAR(10) NOT NULL,
  available_balance DECIMAL(18,2) NOT NULL DEFAULT 0,
  created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,

  CONSTRAINT ck_accounts_currency CHECK (currency IN ('BOB', 'USD')),
  CONSTRAINT ck_accounts_available_balance CHECK (available_balance >= 0)
);

CREATE TABLE IF NOT EXISTS beneficiaries (
  id VARCHAR(36) PRIMARY KEY,
  customer_id VARCHAR(100) NOT NULL,
  alias VARCHAR(30) NOT NULL,
  bank_code VARCHAR(10) NOT NULL,
  account_number VARCHAR(20) NOT NULL,
  currency VARCHAR(10) NOT NULL,
  is_active BOOLEAN NOT NULL DEFAULT TRUE,
  created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,

  CONSTRAINT ck_beneficiaries_currency CHECK (currency IN ('BOB', 'USD')),
  CONSTRAINT ck_beneficiaries_alias_not_empty CHECK (CHAR_LENGTH(TRIM(alias)) > 0),
  CONSTRAINT ck_beneficiaries_bank_code_not_empty CHECK (CHAR_LENGTH(TRIM(bank_code)) > 0),
  CONSTRAINT ck_beneficiaries_account_number_not_empty CHECK (CHAR_LENGTH(TRIM(account_number)) > 0)
);

CREATE TABLE IF NOT EXISTS transfers (
  id VARCHAR(36) PRIMARY KEY,
  customer_id VARCHAR(100) NOT NULL,
  from_account_id VARCHAR(36) NOT NULL,
  beneficiary_id VARCHAR(36) NOT NULL,
  amount DECIMAL(18,2) NOT NULL,
  currency VARCHAR(10) NOT NULL,
  description VARCHAR(140),
  status VARCHAR(20) NOT NULL,
  client_request_id VARCHAR(100) NOT NULL,
  created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,

  CONSTRAINT uq_transfer_idempotency UNIQUE (customer_id, client_request_id),
  CONSTRAINT fk_transfers_account FOREIGN KEY (from_account_id) REFERENCES accounts(id),
  CONSTRAINT fk_transfers_beneficiary FOREIGN KEY (beneficiary_id) REFERENCES beneficiaries(id),
  CONSTRAINT ck_transfers_amount CHECK (amount > 0),
  CONSTRAINT ck_transfers_currency CHECK (currency IN ('BOB', 'USD')),
  CONSTRAINT ck_transfers_status CHECK (status IN ('PENDING', 'COMPLETED', 'REJECTED')),
  CONSTRAINT ck_transfers_client_request_id_not_empty CHECK (CHAR_LENGTH(TRIM(client_request_id)) > 0)
);

CREATE INDEX idx_accounts_customer_currency
  ON accounts (customer_id, currency);

CREATE INDEX idx_beneficiaries_customer_active
  ON beneficiaries (customer_id, is_active);

CREATE INDEX idx_beneficiaries_customer_currency
  ON beneficiaries (customer_id, currency);

CREATE INDEX idx_transfers_customer_created_at
  ON transfers (customer_id, created_at DESC);

CREATE INDEX idx_transfers_customer_status_created_at
  ON transfers (customer_id, status, created_at DESC);

CREATE INDEX idx_transfers_daily_limit_lookup
  ON transfers (from_account_id, currency, status, created_at);
