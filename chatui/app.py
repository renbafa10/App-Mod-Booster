"""
app.py – Flask Chat UI for the Expense Management System.
"""

import os
import secrets

from flask import Flask, render_template, request, jsonify, session
from chat_service import chat

app = Flask(__name__)

_flask_secret = os.environ.get("FLASK_SECRET_KEY")
if not _flask_secret:
    # Generate a random key per process start (sessions won't persist across restarts
    # in dev, but this is safe – set FLASK_SECRET_KEY env var in production).
    _flask_secret = secrets.token_hex(32)
app.secret_key = _flask_secret


@app.route("/")
def index():
    session.setdefault("history", [])
    return render_template("index.html")


@app.route("/chat", methods=["POST"])
def chat_endpoint():
    data = request.get_json(force=True)
    user_message = (data.get("message") or "").strip()

    if not user_message:
        return jsonify({"error": "Empty message"}), 400

    history = session.get("history", [])

    try:
        response_html = chat(user_message, history)
    except Exception as exc:
        response_html = f"<p>Error: {str(exc)}</p>"

    # Update conversation history (store plain text for context)
    history.append({"role": "user",      "content": user_message})
    history.append({"role": "assistant", "content": response_html})

    # Keep last 20 turns to avoid token overflow
    session["history"] = history[-20:]

    return jsonify({"response": response_html})


@app.route("/clear", methods=["POST"])
def clear_history():
    session["history"] = []
    return jsonify({"status": "cleared"})


if __name__ == "__main__":
    port = int(os.environ.get("PORT", 5001))
    app.run(host="0.0.0.0", port=port)
