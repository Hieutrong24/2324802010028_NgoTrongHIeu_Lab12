(function () {
    var root = document.querySelector("[data-chat-room]");

    if (!root) {
        return;
    }

    var serviceRequestId = root.dataset.serviceRequestId;
    var currentUserEmail = (root.dataset.currentUserEmail || "").toLowerCase();
    var messageList = document.getElementById("chatMessages");
    var form = document.getElementById("chatForm");
    var input = document.getElementById("chatMessageInput");
    var sendButton = document.getElementById("chatSendButton");
    var status = document.getElementById("chatConnectionStatus");

    function setStatus(text, cssClass) {
        status.textContent = text;
        status.className = "asc-chat-status " + cssClass;
    }

    function toast(message) {
        if (window.M && M.toast) {
            M.toast({ html: message, displayLength: 3500 });
        }
    }

    function clearMessages() {
        while (messageList.firstChild) {
            messageList.removeChild(messageList.firstChild);
        }
    }

    function appendMessage(item) {
        var senderEmail = (item.senderEmail || "").toLowerCase();
        var isMine = senderEmail === currentUserEmail;
        var row = document.createElement("div");
        var bubble = document.createElement("div");
        var meta = document.createElement("div");
        var sender = document.createElement("strong");
        var time = document.createElement("span");
        var body = document.createElement("div");

        row.className = "asc-chat-message-row" + (isMine ? " mine" : "");
        bubble.className = "asc-chat-bubble";
        meta.className = "asc-chat-message-meta";
        body.className = "asc-chat-message-body";

        sender.textContent = item.senderDisplayName || item.senderEmail || "Unknown";
        time.textContent = formatDate(item.sentAtUtc);
        body.textContent = item.message || "";

        meta.appendChild(sender);
        meta.appendChild(time);
        bubble.appendChild(meta);
        bubble.appendChild(body);
        row.appendChild(bubble);
        messageList.appendChild(row);
        messageList.scrollTop = messageList.scrollHeight;
    }

    function formatDate(value) {
        if (!value) {
            return "";
        }

        var date = new Date(value);

        if (Number.isNaN(date.getTime())) {
            return "";
        }

        return date.toLocaleString();
    }

    if (!window.signalR) {
        setStatus("Client missing", "red lighten-4 red-text text-darken-3");
        return;
    }

    var connection = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/service-request-chat")
        .withAutomaticReconnect([0, 2000, 5000, 10000])
        .configureLogging(signalR.LogLevel.Warning)
        .build();

    connection.on("ChatHistory", function (messages) {
        clearMessages();

        if (!messages || messages.length === 0) {
            var empty = document.createElement("div");
            empty.className = "center-align grey-text asc-chat-empty";
            empty.textContent = "No messages yet.";
            messageList.appendChild(empty);
            return;
        }

        messages.forEach(appendMessage);
    });

    connection.on("ReceiveMessage", function (item) {
        if (item.serviceRequestId !== serviceRequestId) {
            return;
        }

        var empty = messageList.querySelector(".asc-chat-empty");

        if (empty) {
            empty.remove();
        }

        appendMessage(item);
    });

    connection.on("ReceiveNotification", function (notification) {
        if (notification.serviceRequestId === serviceRequestId) {
            toast(notification.title || "New chat message");
        }
    });

    connection.onreconnecting(function () {
        setStatus("Reconnecting", "amber lighten-4 amber-text text-darken-4");
        sendButton.disabled = true;
    });

    connection.onreconnected(function () {
        setStatus("Connected", "green lighten-4 green-text text-darken-4");
        sendButton.disabled = false;
        connection.invoke("JoinGroup", serviceRequestId).catch(function (error) {
            toast(error.message || "Cannot rejoin chat.");
        });
    });

    connection.onclose(function () {
        setStatus("Disconnected", "red lighten-4 red-text text-darken-3");
        sendButton.disabled = true;
    });

    connection.start()
        .then(function () {
            setStatus("Connected", "green lighten-4 green-text text-darken-4");
            return connection.invoke("JoinGroup", serviceRequestId);
        })
        .catch(function (error) {
            setStatus("Disconnected", "red lighten-4 red-text text-darken-3");
            toast(error.message || "Cannot connect to chat.");
        });

    form.addEventListener("submit", function (event) {
        event.preventDefault();

        var message = input.value.trim();

        if (!message) {
            return;
        }

        sendButton.disabled = true;

        connection.invoke("SendMessageToGroup", serviceRequestId, message)
            .then(function () {
                input.value = "";
                if (window.M) {
                    M.textareaAutoResize(input);
                    M.updateTextFields();
                }
            })
            .catch(function (error) {
                toast(error.message || "Cannot send message.");
            })
            .finally(function () {
                sendButton.disabled = connection.state !== signalR.HubConnectionState.Connected;
            });
    });
})();
