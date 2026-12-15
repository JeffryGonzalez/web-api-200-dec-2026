
# Some concurrency notes

## Browsers and entity tags

A wise man once asked: "Is there built-in support for ETags in Angular? Or do you need to roll your own If-Match tags?"

A not so wise man responded: "It depends".

E-Tags are on responses from GET requests* (maybe post, come back to this.)

"Representations" - A view of a resource (thingy) at a point in time. "Data on the outside" (Pat Helland)

GET requests should have a cache-control header (could be `no-cache`)

GET requests, it is pretty automatic.

If the response has a `Cache-Control`: must-revalidate` and an e-tag,
when you ask for that SAME THING (URL ) again, the browser handles it.

Conditional Get:

GET /vendors/3893893839
If-None-Match: {stored etag}

304 - This is good. Use this.
200 - new thing, new e-tag

// How would the browser KNOW it needs to send the e-tag?
POST /vendors/3893893839
If-Match: {stored etag}

3 day Angular State Management.

GET /employees/jeff-g

200 Ok
Cache-Control: private 10
ETag: 93839839
{


}


POST /employee-promotion-requests
ETag: 93839839

{
    "to": "Janitor"
}

## Idempotency key

"Is the expectation for using Idempotency-Key that any subsequent POSTs with the same key should return the same response as the original would? Like 201 with the created entity? Or something other than 201?"

This one is easier:


[Idempotency Key at MDN](https://developer.mozilla.org/en-US/docs/Web/HTTP/Reference/Headers/Idempotency-Key)

Request processing
On receiving a POST or PATCH request with an Idempotency-Key on an endpoint that requires it, the server should check whether it already has received a request with that key.

- if it hasn't, the server should perform the operation and respond, and then store the key.
- If it has, it should not perform the operation, but should respond as though it had.