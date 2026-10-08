// Same-origin JSON transport only; no business endpoints are introduced here.
export class HttpError extends Error {
    constructor(message, status, problem = null) {
        super(message);
        this.name = "HttpError";
        this.status = status;
        this.problem = problem;
    }
}

export async function requestJson(path, { method = "GET", body, signal } = {}) {
    const url = new URL(path, window.location.origin);
    if (url.origin !== window.location.origin) {
        throw new Error("Only same-origin requests are supported.");
    }

    method = method.toUpperCase();
    const headers = new Headers({ Accept: "application/json" });
    if (!["GET", "HEAD", "OPTIONS"].includes(method)) {
        const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;
        if (!token) {
            throw new Error("The request verification token is missing.");
        }
        headers.set("RequestVerificationToken", token);
    }
    if (body !== undefined) {
        headers.set("Content-Type", "application/json");
    }

    const response = await fetch(url, {
        method,
        headers,
        credentials: "same-origin",
        body: body === undefined ? undefined : JSON.stringify(body),
        signal
    });
    const text = await response.text();
    let result = null;
    if (text) {
        try {
            result = JSON.parse(text);
        } catch {
            throw new HttpError("The server returned an invalid JSON response.", response.status);
        }
    }
    if (!response.ok) {
        throw new HttpError(result?.title || "The request failed.", response.status, result);
    }

    return result;
}
