(function () {
    var rows = Array.prototype.slice.call(
        document.querySelectorAll("[data-service-request-id]")
    );

    if (rows.length === 0 || !window.signalR) {
        return;
    }

    var requestIds = rows
        .map(function (row) {
            return row.dataset.serviceRequestId;
        })
        .filter(function (id, index, values) {
            return id && values.indexOf(id) === index;
        });

    if (requestIds.length === 0) {
        return;
    }

    function toast(message) {
        if (window.M && M.toast) {
            M.toast({ html: message, displayLength: 4500 });
        }
    }

    function markChatButton(serviceRequestId) {
        var links = document.querySelectorAll(".js-chat-link");

        links.forEach(function (link) {
            if (link.dataset.serviceRequestId !== serviceRequestId) {
                return;
            }

            var count = Number(link.dataset.unread || "0") + 1;
            link.dataset.unread = count.toString();
            link.classList.remove("teal");
            link.classList.add("orange", "darken-2");
            link.setAttribute("title", count + " unread chat message(s)");
        });
    }

    var connection = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/service-request-chat")
        .withAutomaticReconnect([0, 2000, 5000, 10000])
        .configureLogging(signalR.LogLevel.Warning)
        .build();

    connection.on("ReceiveNotification", function (notification) {
        if (!notification || requestIds.indexOf(notification.serviceRequestId) === -1) {
            return;
        }

        markChatButton(notification.serviceRequestId);
        toast(notification.title || "New chat message");
    });

    function watchGroups() {
        requestIds.forEach(function (id) {
            connection.invoke("WatchGroup", id).catch(function () {
                // The server still enforces access; ignore stale rows if any.
            });
        });
    }

    connection.onreconnected(watchGroups);

    connection.start()
        .then(watchGroups)
        .catch(function () {
            toast("Realtime chat notifications are unavailable.");
        });
})();
