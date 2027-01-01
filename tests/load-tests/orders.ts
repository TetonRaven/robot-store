import http from 'k6/http';
import { check } from 'k6';

// Override any setting with -e NAME=value, for example:
//   k6 run -e ITEMS_MAX=3 -e INVALID_PRODUCT_RATE=0.1 tests/load-tests/orders.ts
// Pass a token as a shell variable instead, which keeps it out of k6's arguments:
//   AUTH_TOKEN="$(pbpaste)" k6 run tests/load-tests/orders.ts
const baseUrl = __ENV.BASE_URL || 'http://localhost:5158';
const headers = requestHeaders(__ENV.AUTH_TOKEN);

// Inclusive ranges, set by <NAME>_MIN and <NAME>_MAX. The ID ranges should match
// the customers and products that exist.
const customerIds = rangeFromEnv('CUSTOMER_ID', 1, 10);
const productIds = rangeFromEnv('PRODUCT_ID', 1, 12);
const itemCounts = rangeFromEnv('ITEMS', 1, 5);
const quantities = rangeFromEnv('QUANTITY', 1, 3);

// Fraction (0-1) of orders given a customer or product ID outside its range.
const invalidCustomerRate = rateFromEnv('INVALID_CUSTOMER_RATE');
const invalidProductRate = rateFromEnv('INVALID_PRODUCT_RATE');

export const options = {
  discardResponseBodies: true,
  scenarios: {
    createOrders: {
      executor: 'constant-arrival-rate',

      // How long the test lasts
      duration: '2m',

      // How many iterations per timeUnit
      rate: Number(__ENV.RATE || 10),

      // Start `rate` iterations per second
      timeUnit: '1s',

      preAllocatedVUs: 30,
      maxVUs: 3000,
    },
  },
};

export default function () {
  const { order, expectedStatus } = randomOrder();

  const response = http.post(`${baseUrl}/api/orders`, JSON.stringify(order), {
    headers,
    // Deliberately invalid orders should not count toward http_req_failed.
    responseCallback: http.expectedStatuses(expectedStatus),
  });

  check(response, {
    'status is as expected': (r) => r.status === expectedStatus,
  });
}

function randomOrder() {
  const invalidCustomer = Math.random() < invalidCustomerRate;
  const invalidProduct = Math.random() < invalidProductRate;

  const itemCount = Math.min(randomInt(itemCounts), productIds.max - productIds.min + 1);

  // Distinct products: the API merges duplicates, which could exceed the quantity range.
  const selectedIds = new Set<number>();
  while (selectedIds.size < itemCount) {
    selectedIds.add(randomInt(productIds));
  }

  const items = [...selectedIds].map((productId) => ({
    productId,
    quantity: randomInt(quantities),
  }));

  if (invalidProduct) {
    items[randomInt({ min: 0, max: items.length - 1 })].productId = outOfRange(productIds);
  }

  return {
    order: {
      customerId: invalidCustomer ? outOfRange(customerIds) : randomInt(customerIds),
      items,
    },
    expectedStatus: invalidCustomer || invalidProduct ? 400 : 201,
  };
}

// The token is optional because authentication is off by default in Local.
function requestHeaders(authToken: string | undefined): Record<string, string> {
  const headers: Record<string, string> = { 'Content-Type': 'application/json' };

  if (authToken === undefined) {
    return headers;
  }

  const token = authToken.trim().replace(/^Bearer\s+/i, '');

  // Catches an empty or stale clipboard. The message must not echo the value.
  if (!/^[\w-]+\.[\w-]+\.[\w-]+$/.test(token)) {
    console.log(token);
    throw new Error('AUTH_TOKEN is set but is not a JWT. Copy the access token again.');
  }

  headers.Authorization = `Bearer ${token}`;
  return headers;
}

interface Range {
  min: number;
  max: number;
}

function randomInt({ min, max }: Range): number {
  return min + Math.floor(Math.random() * (max - min + 1));
}

// Up to 10 above or below the range. With a minimum of 1, "below" means zero or negative.
function outOfRange({ min, max }: Range): number {
  const offset = randomInt({ min: 1, max: 10 });
  return Math.random() < 0.5 ? min - offset : max + offset;
}

function rangeFromEnv(name: string, defaultMin: number, defaultMax: number): Range {
  const min = Number(__ENV[`${name}_MIN`] || defaultMin);
  const max = Number(__ENV[`${name}_MAX`] || defaultMax);

  if (!Number.isInteger(min) || !Number.isInteger(max) || min < 1 || min > max) {
    throw new Error(`${name}_MIN and ${name}_MAX must be integers with 1 <= min <= max`);
  }

  return { min, max };
}

function rateFromEnv(name: string): number {
  const rate = Number(__ENV[name] || 0);

  if (!(rate >= 0 && rate <= 1)) {
    throw new Error(`${name} must be a number from 0 to 1`);
  }

  return rate;
}