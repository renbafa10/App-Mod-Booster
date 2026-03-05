"""
chat_service.py
Azure OpenAI chat service with function calling for the Expense Management System.
Falls back gracefully if OpenAI is not configured.
"""

import html
import json
import re
import requests

from appsettings import (
    OPENAI_ENDPOINT,
    OPENAI_DEPLOYMENT_NAME,
    MANAGED_IDENTITY_CLIENT_ID,
    EXPENSE_API_BASE_URL,
)

_openai_configured = bool(OPENAI_ENDPOINT)
_client = None

def _get_openai_client():
    """Lazily initialise the Azure OpenAI client with Managed Identity auth."""
    global _client
    if _client is not None:
        return _client

    if not _openai_configured:
        return None

    from openai import AzureOpenAI
    from azure.identity import ManagedIdentityCredential, DefaultAzureCredential

    if MANAGED_IDENTITY_CLIENT_ID:
        credential = ManagedIdentityCredential(client_id=MANAGED_IDENTITY_CLIENT_ID)
    else:
        credential = DefaultAzureCredential()

    # Obtain a token for Azure Cognitive Services
    token = credential.get_token("https://cognitiveservices.azure.com/.default")

    _client = AzureOpenAI(
        azure_endpoint=OPENAI_ENDPOINT,
        api_version="2024-02-01",
        api_key=token.token,
    )
    return _client


# ---- Tool definitions -------------------------------------------------------

TOOLS = [
    {
        "type": "function",
        "function": {
            "name": "get_expenses",
            "description": "Get all expense claims from the system.",
            "parameters": {"type": "object", "properties": {}, "required": []},
        },
    },
    {
        "type": "function",
        "function": {
            "name": "get_pending_expenses",
            "description": "Get all submitted expenses awaiting manager approval.",
            "parameters": {"type": "object", "properties": {}, "required": []},
        },
    },
    {
        "type": "function",
        "function": {
            "name": "create_expense",
            "description": "Create a new expense claim (Draft status).",
            "parameters": {
                "type": "object",
                "properties": {
                    "user_id":      {"type": "integer", "description": "Employee user ID"},
                    "category_id":  {"type": "integer", "description": "Category ID (1=Travel, 2=Meals, 3=Supplies, 4=Accommodation, 5=Other)"},
                    "amount_minor": {"type": "integer", "description": "Amount in pence (e.g. £12.50 = 1250)"},
                    "expense_date": {"type": "string",  "description": "Date in YYYY-MM-DD format"},
                    "description":  {"type": "string",  "description": "Description of the expense"},
                },
                "required": ["user_id", "category_id", "amount_minor", "expense_date"],
            },
        },
    },
    {
        "type": "function",
        "function": {
            "name": "approve_expense",
            "description": "Approve a submitted expense.",
            "parameters": {
                "type": "object",
                "properties": {
                    "expense_id":  {"type": "integer", "description": "The expense ID to approve"},
                    "reviewed_by": {"type": "integer", "description": "Manager user ID performing the approval"},
                },
                "required": ["expense_id", "reviewed_by"],
            },
        },
    },
    {
        "type": "function",
        "function": {
            "name": "reject_expense",
            "description": "Reject a submitted expense.",
            "parameters": {
                "type": "object",
                "properties": {
                    "expense_id":  {"type": "integer", "description": "The expense ID to reject"},
                    "reviewed_by": {"type": "integer", "description": "Manager user ID performing the rejection"},
                },
                "required": ["expense_id", "reviewed_by"],
            },
        },
    },
]


# ---- Function implementations -----------------------------------------------

def _api_get(path: str):
    try:
        r = requests.get(f"{EXPENSE_API_BASE_URL}{path}", timeout=10)
        r.raise_for_status()
        return r.json()
    except Exception as exc:
        return {"error": str(exc)}


def _api_put(path: str, params: dict | None = None):
    try:
        r = requests.put(f"{EXPENSE_API_BASE_URL}{path}", params=params, timeout=10)
        r.raise_for_status()
        return {"success": True}
    except Exception as exc:
        return {"error": str(exc)}


def _api_post(path: str, body: dict):
    try:
        r = requests.post(f"{EXPENSE_API_BASE_URL}{path}", json=body, timeout=10)
        r.raise_for_status()
        return r.json()
    except Exception as exc:
        return {"error": str(exc)}


def _execute_tool(name: str, arguments: dict) -> str:
    if name == "get_expenses":
        result = _api_get("/api/expenses")
    elif name == "get_pending_expenses":
        result = _api_get("/api/expenses/pending")
    elif name == "create_expense":
        body = {
            "userId":      arguments["user_id"],
            "categoryId":  arguments["category_id"],
            "amountMinor": arguments["amount_minor"],
            "currency":    "GBP",
            "expenseDate": arguments["expense_date"],
            "description": arguments.get("description", ""),
        }
        result = _api_post("/api/expenses", body)
    elif name == "approve_expense":
        result = _api_put(
            f"/api/expenses/{arguments['expense_id']}/approve",
            params={"reviewedBy": arguments["reviewed_by"]},
        )
    elif name == "reject_expense":
        result = _api_put(
            f"/api/expenses/{arguments['expense_id']}/reject",
            params={"reviewedBy": arguments["reviewed_by"]},
        )
    else:
        result = {"error": f"Unknown tool: {name}"}

    return json.dumps(result, default=str)


# ---- Markdown-like formatting -----------------------------------------------

def _format_response(text: str) -> str:
    """
    Convert plain text assistant response to safe HTML.
    Escapes raw input first, then applies light markdown formatting.
    """
    escaped = html.escape(text)

    # Convert **bold**
    escaped = re.sub(r"\*\*(.+?)\*\*", r"<strong>\1</strong>", escaped)

    # Convert bullet lists (lines starting with - or *)
    lines = escaped.split("\n")
    html_lines = []
    in_list = False
    for line in lines:
        stripped = line.strip()
        if stripped.startswith("- ") or stripped.startswith("* "):
            if not in_list:
                html_lines.append("<ul>")
                in_list = True
            html_lines.append(f"<li>{stripped[2:]}</li>")
        else:
            if in_list:
                html_lines.append("</ul>")
                in_list = False
            if stripped:
                html_lines.append(f"<p>{stripped}</p>")
    if in_list:
        html_lines.append("</ul>")

    return "\n".join(html_lines)


# ---- Main chat function ------------------------------------------------------

SYSTEM_PROMPT = (
    "You are a helpful assistant for an Expense Management System. "
    "You can help employees submit expenses and help managers approve or reject them. "
    "When listing expenses, format them clearly with amounts in GBP (divide pence by 100). "
    "Be concise and friendly."
)


def chat(user_message: str, history: list[dict]) -> str:
    """
    Process a user message and return a formatted HTML response.
    Falls back to a static message if OpenAI is not configured.
    """
    if not _openai_configured:
        return (
            "<p>GenAI services not deployed. "
            "Run <strong>deploy-with-chat.sh</strong> to enable AI features.</p>"
        )

    client = _get_openai_client()
    if client is None:
        return "<p>Unable to connect to Azure OpenAI. Please check configuration.</p>"

    messages = [{"role": "system", "content": SYSTEM_PROMPT}]
    messages.extend(history)
    messages.append({"role": "user", "content": user_message})

    # Function-calling loop
    for _ in range(5):
        response = client.chat.completions.create(
            model=OPENAI_DEPLOYMENT_NAME,
            messages=messages,
            tools=TOOLS,
            tool_choice="auto",
        )
        msg = response.choices[0].message

        if msg.tool_calls:
            messages.append(msg)
            for tc in msg.tool_calls:
                args = json.loads(tc.function.arguments)
                tool_result = _execute_tool(tc.function.name, args)
                messages.append({
                    "role": "tool",
                    "tool_call_id": tc.id,
                    "content": tool_result,
                })
        else:
            return _format_response(msg.content or "")

    return "<p>Sorry, I could not complete your request. Please try again.</p>"
