#!/bin/bash
# First-start bootstrap of PostgreSQL roles and databases (ADR-10.01 #4).
#  * NOLOGIN owner roles own all application objects; migrator logins are members that run DDL;
#  * runtime logins get only the DML grants written by the owner-scoped migrations;
#  * the Keycloak database is separate and private to the keycloak login;
#  * PUBLIC privileges on databases and the public schema are revoked.
# Passwords come from secret files; nothing secret is written to logs.
set -euo pipefail
pw() { tr -d '\r\n' < "/run/secrets/$1"; }
psql -v ON_ERROR_STOP=1 --username postgres --dbname postgres <<SQL
CREATE ROLE governance_owner NOLOGIN;
CREATE ROLE broker_owner NOLOGIN;
CREATE ROLE governance_migrator LOGIN PASSWORD '$(pw governance_migrator_password)' IN ROLE governance_owner;
CREATE ROLE broker_migrator LOGIN PASSWORD '$(pw broker_migrator_password)' IN ROLE broker_owner;
CREATE ROLE governance_runtime LOGIN PASSWORD '$(pw governance_db_password)';
CREATE ROLE broker_runtime LOGIN PASSWORD '$(pw broker_db_password)';
CREATE ROLE evidence_reader LOGIN PASSWORD '$(pw evidence_reader_password)';
CREATE ROLE keycloak LOGIN PASSWORD '$(pw keycloak_db_password)';
CREATE DATABASE mcp_governance;
CREATE DATABASE keycloak OWNER keycloak;
REVOKE ALL ON DATABASE mcp_governance FROM PUBLIC;
REVOKE ALL ON DATABASE keycloak FROM PUBLIC;
GRANT CONNECT ON DATABASE mcp_governance TO governance_runtime, governance_migrator, broker_runtime, broker_migrator, evidence_reader;
GRANT CREATE ON DATABASE mcp_governance TO governance_owner, broker_owner;
GRANT CONNECT ON DATABASE keycloak TO keycloak;
SQL
psql -v ON_ERROR_STOP=1 --username postgres --dbname mcp_governance <<SQL
REVOKE ALL ON SCHEMA public FROM PUBLIC;
SQL
