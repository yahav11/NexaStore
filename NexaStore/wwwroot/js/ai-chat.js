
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

        container.className = "ai-message";

        if (alertClass === "alert-danger") {

            container.classList.add("ai-message-error");

        } else if (sender === "You") {

            container.classList.add("ai-message-user");

        } else {

            container.classList.add("ai-message-assistant");
        }

        const title = document.createElement("strong");

        title.className = "ai-message-title";
        title.textContent = sender;

        const text = document.createElement("p");

        text.className = "ai-message-text";
        text.textContent = message;

        container.appendChild(title);
        container.appendChild(text);

        chatMessages.appendChild(container);

        scrollToBottom();
    }

    function addProduct(product) {

        const card = document.createElement("div");

        card.className = "ai-product-card";

        const body = document.createElement("div");

        body.className = "ai-product-body";

        const title = document.createElement("h3");

        title.className = "ai-product-title";
        title.textContent = product.name;

        body.appendChild(title);

        const badges = document.createElement("div");

        badges.className = "ai-product-badges";

        const category = document.createElement("span");

        category.className = "ai-category-badge";

        category.textContent =
            product.categoryName || "Not available";

        badges.appendChild(category);

        const stock = document.createElement("span");

        stock.className = "ai-stock-badge";

        if (product.stockQuantity > 0) {

            stock.textContent =
                `In stock: ${product.stockQuantity}`;

        } else {

            stock.classList.add("ai-stock-unavailable");
            stock.textContent = "Out of stock";
        }

        badges.appendChild(stock);

        body.appendChild(badges);

        const priceParagraph = document.createElement("p");

        priceParagraph.className = "ai-product-price";

        priceParagraph.appendChild(createPrice(product));

        body.appendChild(priceParagraph);

        const divider = document.createElement("hr");

        divider.className = "ai-product-divider";

        body.appendChild(divider);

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

        container.className = "ai-price-container";

        const formatPrice = function (price) {

            return Number(price).toLocaleString("en-US", {
                minimumFractionDigits: 2,
                maximumFractionDigits: 2
            }) + " ₪";
        };

        if (product.currentPrice < product.originalPrice) {

            const originalPrice = document.createElement("del");

            originalPrice.className = "ai-original-price";

            originalPrice.textContent =
                formatPrice(product.originalPrice);

            container.appendChild(originalPrice);

            const discountPrice = document.createElement("strong");

            discountPrice.className = "ai-discount-price";

            discountPrice.textContent =
                formatPrice(product.currentPrice);

            container.appendChild(discountPrice);

        } else {

            const currentPrice = document.createElement("strong");

            currentPrice.className = "ai-current-price";

            currentPrice.textContent =
                formatPrice(product.currentPrice);

            container.appendChild(currentPrice);
        }

        return container;
    }

    function createDetailsLink(product) {

        const link = document.createElement("a");

        link.className = "ai-details-button";

        link.textContent = "View Details";

        link.href =
            `/Products/Details/${encodeURIComponent(product.id)}`;

        return link;
    }

    function addComparison(products) {

        const container = document.createElement("div");

        container.className = "ai-comparison-card";

        const heading = document.createElement("h3");

        heading.className = "ai-comparison-title";

        heading.textContent = "Product Comparison";

        container.appendChild(heading);

        const tableContainer = document.createElement("div");

        tableContainer.className = "ai-comparison-table-container";

        const table = document.createElement("table");

        table.className = "ai-comparison-table";

        const header = table.createTHead().insertRow();

        const featureHeader = document.createElement("th");

        featureHeader.scope = "col";
        featureHeader.textContent = "Feature";

        header.appendChild(featureHeader);

        products.forEach(function (product) {

            const cell = document.createElement("th");

            cell.scope = "col";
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

            const label = document.createElement("th");

            label.scope = "row";
            label.textContent = field[0];

            row.appendChild(label);

            products.forEach(function (product) {

                const cell = row.insertCell();

                const value = product[field[1]];

                if (field[1] === "stockQuantity") {
                    cell.textContent = value > 0 ? `In stock: ${value}` : "Out of stock";
                    return;
                }

                cell.textContent =
                    value === null ||
                    value === undefined ||
                    value === ""
                        ? "Not available"
                        : String(value);
            });
        });

        const priceRow = body.insertRow();

        const priceLabel = document.createElement("th");

        priceLabel.scope = "row";
        priceLabel.textContent = "Price";

        priceRow.appendChild(priceLabel);

        products.forEach(function (product) {

            const cell = priceRow.insertCell();

            cell.appendChild(createPrice(product));
        });

        const linksRow = body.insertRow();

        const linksLabel = document.createElement("th");

        linksLabel.scope = "row";
        linksLabel.textContent = "Details";

        linksRow.appendChild(linksLabel);

        products.forEach(function (product) {

            const cell = linksRow.insertCell();

            cell.appendChild(createDetailsLink(product));
        });

        tableContainer.appendChild(table);

        container.appendChild(tableContainer);

        chatMessages.appendChild(container);

        scrollToBottom();
    }

    function addProductField(container, label, value) {

        const field = document.createElement("div");

        field.className = "ai-product-field";

        const title = document.createElement("strong");

        title.className = "ai-product-field-label";
        title.textContent = label;

        const paragraph = document.createElement("p");

        paragraph.className = "ai-product-field-value";

        paragraph.textContent =
            value === null ||
            value === undefined ||
            value === ""
                ? "Not available"
                : String(value);

        field.appendChild(title);

        field.appendChild(paragraph);

        container.appendChild(field);
    }

    function scrollToBottom() {

        chatMessages.scrollTop = chatMessages.scrollHeight;
    }
});
