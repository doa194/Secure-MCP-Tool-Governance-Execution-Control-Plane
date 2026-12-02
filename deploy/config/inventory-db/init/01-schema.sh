#!/bin/bash
# Synthetic stock data plus the group roles that Vault-issued dynamic credentials inherit:
#   inventory_reader  -> SELECT only;  inventory_writer -> SELECT/INSERT/UPDATE.
# vault_admin may create short-lived login roles that join these groups, and nothing else.
set -euo pipefail
pw() { tr -d '\r\n' < "/run/secrets/$1"; }
psql -v ON_ERROR_STOP=1 --username postgres --dbname inventory <<SQL
CREATE TABLE items (sku text PRIMARY KEY, quantity integer NOT NULL CHECK (quantity >= 0), warehouse text NOT NULL);
CREATE TABLE adjustments (operation_key text PRIMARY KEY, sku text NOT NULL REFERENCES items(sku), delta integer NOT NULL, applied_at timestamptz NOT NULL DEFAULT now());
INSERT INTO items VALUES ('SKU-1001', 500, 'staging-east'), ('SKU-1002', 120, 'staging-east'), ('SKU-2001', 75, 'staging-west');
CREATE ROLE inventory_reader NOLOGIN;
CREATE ROLE inventory_writer NOLOGIN;
GRANT CONNECT ON DATABASE inventory TO inventory_reader, inventory_writer;
GRANT USAGE ON SCHEMA public TO inventory_reader, inventory_writer;
GRANT SELECT ON items, adjustments TO inventory_reader;
GRANT SELECT, INSERT, UPDATE ON items, adjustments TO inventory_writer;
CREATE ROLE vault_admin LOGIN CREATEROLE PASSWORD '$(pw inventory_vault_admin_password)';
GRANT inventory_reader, inventory_writer TO vault_admin WITH ADMIN OPTION;
REVOKE ALL ON DATABASE inventory FROM PUBLIC;
GRANT CONNECT ON DATABASE inventory TO vault_admin;
SQL
