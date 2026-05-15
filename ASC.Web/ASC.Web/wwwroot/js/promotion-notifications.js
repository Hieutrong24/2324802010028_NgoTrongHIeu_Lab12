(function () {
    if (!window.signalR) {
        return;
    }

    function toast(message) {
        if (window.M && M.toast) {
            M.toast({ html: message, displayLength: 4500 });
        }
    }

    function handlePromotion(promotion) {
        var title = promotion && promotion.title ? promotion.title : "Promotion";

        toast("New promotion: " + title);

        if (document.querySelector("[data-promotions-page='true']")) {
            window.setTimeout(function () {
                window.location.reload();
            }, 1200);
        }
    }

    var connection = new signalR.HubConnectionBuilder()
        .withUrl("/promotionHub")
        .withAutomaticReconnect([0, 2000, 5000, 10000])
        .configureLogging(signalR.LogLevel.Warning)
        .build();

    connection.on("PromotionCreated", handlePromotion);
    connection.on("PromotionPublished", handlePromotion);

    connection.start().catch(function () {
        // Promotion notifications are non-blocking; the page should keep working offline.
    });
})();
