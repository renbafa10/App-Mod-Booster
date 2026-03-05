#!/usr/bin/env python3
"""
run-sql.py
Runs the database schema SQL script against Azure SQL using Azure AD authentication.
Uses DefaultAzureCredential (works with az login, managed identity, etc.)
"""

import struct
import pyodbc
from azure.identity import DefaultAzureCredential

# ---- Configuration ----------------------------------------------------------
SERVER   = "YOUR-SERVER.database.windows.net"
DATABASE = "ExpenseDB"
SQL_SCRIPT_FILE = "Database-Schema/database_schema.sql"
# -----------------------------------------------------------------------------

def get_connection():
    credential = DefaultAzureCredential()
    token = credential.get_token("https://database.windows.net/.default")

    # Pack the token bytes as required by ODBC driver
    token_bytes = token.token.encode("UTF-16-LE")
    token_struct = struct.pack(f"<I{len(token_bytes)}s", len(token_bytes), token_bytes)

    conn_str = (
        f"Driver={{ODBC Driver 18 for SQL Server}};"
        f"Server=tcp:{SERVER},1433;"
        f"Database={DATABASE};"
        f"Encrypt=yes;"
        f"TrustServerCertificate=no;"
        f"Connection Timeout=30;"
    )
    conn = pyodbc.connect(conn_str, attrs_before={1256: token_struct})
    return conn


def run_sql_script(script_path: str):
    print(f"Reading SQL script: {script_path}")
    with open(script_path, "r", encoding="utf-8") as f:
        sql_content = f.read()

    # Split on GO statements (SQL Server batch separator)
    batches = [b.strip() for b in sql_content.split("\nGO") if b.strip()]

    print(f"Connecting to {SERVER} / {DATABASE}…")
    conn = get_connection()
    conn.autocommit = True
    cursor = conn.cursor()

    for i, batch in enumerate(batches, 1):
        if not batch:
            continue
        try:
            cursor.execute(batch)
            print(f"  [OK] Batch {i}")
        except pyodbc.Error as e:
            print(f"  [WARN] Batch {i} – {e}")

    cursor.close()
    conn.close()
    print("Done.")


if __name__ == "__main__":
    run_sql_script(SQL_SCRIPT_FILE)
