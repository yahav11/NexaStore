document.addEventListener("DOMContentLoaded", function () {

    const form = document.getElementById("aiChatForm");
    const questionInput = document.getElementById("question");
    const chatMessages = document.getElementById("chatMessages");
    const sendButton = document.getElementById("sendButton");
    const loadingMessage = document.getElementById("loadingMessage");

    form.addEventListener("submit", async function (event) {

        event.preventDefault();

        const question = questionInput.value.trim();

        if (!question || sendButton.disabled) {
            return;
        }

        addMessage("You", question, "alert-primary");

        sendButton.disabled = true;
        questionInput.disabled = true;
        loadingMessage.classList.remove("d-none");

        questionInput.value = "";

        try {

            const token = form.querySelector(
                'input[name="__RequestVerificationToken"]'
            ).value;

            const response = await fetch(form.action, {

                method: "POST",

                headers: {
                    "Content-Type": "application/json",
                    "RequestVerificationToken": token
                },

                body: JSON.stringify({
                    question: question
                })

            });

            const data = await response.json();

            if (!response.ok || !data.success) {

                addMessage(
                    "AI Assistant",
                    data.message || "The AI service is currently unavailable.",
                    "alert-danger"
                );

                return;
            }

            addMessage(
                "AI Assistant",
                data.message,
                "alert-light"
            );

            if (Array.isArray(data.products)) {

                if (data.isComparison &&
                    data.products.length === 2) {

                    addComparison(data.products);

                } else {

                    data.products.forEach(function (product) {
                        addProduct(product);
                    });

                }
            }

        } catch (error) {

            addMessage(
                "AI Assistant",
                "Unable to connect to the AI service. Please try again later.",
                "alert-danger"
            );

        } finally {

            sendButton.disabled = false;
            questionInput.disabled = false;

            loadingMessage.classList.add("d-none");

            questionInput.focus();
        }
    });

    function addMessage(sender, message, alertClass) {

        const container = document.createElement("div");

        container.className = `alert ${alertClass} border`;

        const title = document.createElement("strong");
        title.textContent = sender;

        const text = document.createElement("p");
        text.className = "mb-0";
        text.textContent = message;

        container.appendChild(title);
        container.appendChild(text);

        chatMessages.appendChild(container);

        scrollToBottom();
    }

    function addProduct(product) {

        const card = document.createElement("div");
        card.className = "card mb-3";

        const body = document.createElement("div");
        body.className = "card-body";

        const title = document.createElement("h5");
        title.textContent = product.name;

        body.appendChild(title);

        addProductField(
            body,
            "Category",
            product.categoryName
        );

        const priceParagraph = document.createElement("p");

        priceParagraph.className = "mb-2";

        const priceLabel = document.createElement("strong");
        priceLabel.textContent = "Price: ";

        priceParagraph.appendChild(priceLabel);
        priceParagraph.appendChild(createPrice(product));

        body.appendChild(priceParagraph);

        addProductField(
            body,
            "Stock",
            product.stockQuantity
        );

        addProductField(
            body,
            "Description",
            product.description
        );

        addProductField(
            body,
            "Specifications",
            product.specifications || "Not available"
        );

        body.appendChild(createDetailsLink(product));

        card.appendChild(body);

        chatMessages.appendChild(card);

        scrollToBottom();
    }

    function createPrice(product) {

        const container = document.createElement("span");

        if (product.currentPrice < product.originalPrice) {

            const originalPrice = document.createElement("del");

            originalPrice.className = "text-muted me-2";

            originalPrice.textContent =
                Number(product.originalPrice).toFixed(2);

            container.appendChild(originalPrice);

            const discountPrice = document.createElement("strong");

            discountPrice.className = "text-success";

            discountPrice.textContent =
                Number(product.currentPrice).toFixed(2);

            container.appendChild(discountPrice);

        } else {

            container.textContent =
                Number(product.currentPrice).toFixed(2);
        }

        return container;
    }

    function createDetailsLink(product) {

        const link = document.createElement("a");

        link.className = "btn btn-primary btn-sm";

        link.textContent = "View Details";

        link.href =
            `/Products/Details/${encodeURIComponent(product.id)}`;

        return link;
    }

    function addComparison(products) {

        const container = document.createElement("div");

        container.className = "table-responsive mb-3";

        const heading = document.createElement("h5");

        heading.textContent = "Product Comparison";

        container.appendChild(heading);

        const table = document.createElement("table");

        table.className =
            "table table-bordered table-striped";

        const header = table.createTHead().insertRow();

        const featureHeader = document.createElement("th");
        featureHeader.textContent = "Feature";

        header.appendChild(featureHeader);

        products.forEach(function (product) {

            const cell = document.createElement("th");

            cell.textContent = product.name;

            header.appendChild(cell);
        });

        const body = table.createTBody();

        const fields = [
            ["Category", "categoryName"],
            ["Stock", "stockQuantity"],
            ["Description", "description"],
            ["Specifications", "specifications"]
        ];

        fields.forEach(function (field) {

            const row = body.insertRow();

            const label = row.insertCell();

            label.textContent = field[0];

            products.forEach(function (product) {

                const cell = row.insertCell();

                cell.textContent =
                    product[field[1]] || "Not available";
            });
        });

        const priceRow = body.insertRow();

        priceRow.insertCell().textContent = "Price";

        products.forEach(function (product) {

            const cell = priceRow.insertCell();

            cell.appendChild(createPrice(product));
        });

        const linksRow = body.insertRow();

        linksRow.insertCell().textContent = "Details";

        products.forEach(function (product) {

            const cell = linksRow.insertCell();

            cell.appendChild(createDetailsLink(product));
        });

        container.appendChild(table);

        chatMessages.appendChild(container);

        scrollToBottom();
    }

    function addProductField(container, label, value) {

        const paragraph = document.createElement("p");

        paragraph.className = "mb-2";

        const title = document.createElement("strong");

        title.textContent = `${label}: `;

        paragraph.appendChild(title);

        paragraph.appendChild(
            document.createTextNode(
                String(value ?? "Not available")
            )
        );

        container.appendChild(paragraph);
    }

    function scrollToBottom() {

        chatMessages.scrollTop = chatMessages.scrollHeight;
    }
});