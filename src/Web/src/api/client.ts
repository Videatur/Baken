import { config } from '../config';

type Headers = Record<string, string>;

/** An answer of the API that isn't a success. The message can be shown to the user. */
export class ApiError extends Error {
  constructor(
    readonly status: number,
    message: string,
  ) {
    super(message);
  }
}

/** Sends requests to the API and turns its error answers into {@link ApiError}s. */
export class ApiClient {
  constructor(private readonly authHeaders: () => Promise<Headers>) {}

  get<T>(path: string): Promise<T> {
    return this.requestJson<T>('GET', path);
  }

  /** Like get, but "not found" is a normal answer: it means there is nothing yet. */
  async find<T>(path: string): Promise<T | null> {
    try {
      return await this.get<T>(path);
    } catch (error) {
      if (error instanceof ApiError && error.status === 404) return null;
      throw error;
    }
  }

  post<T = void>(path: string, body?: unknown): Promise<T> {
    return this.requestJson<T>('POST', path, body);
  }

  put<T = void>(path: string, body: unknown): Promise<T> {
    return this.requestJson<T>('PUT', path, body);
  }

  async upload(path: string, fields: Record<string, string | File>): Promise<void> {
    const form = new FormData();
    Object.entries(fields).forEach(([name, value]) => form.append(name, value));
    await this.send('POST', path, form);
  }

  /** Files need the sign-in header too, so a plain link can't download them. */
  async download(path: string, fileName: string): Promise<void> {
    const response = await this.send('GET', path);
    saveFile(await response.blob(), fileName);
  }

  private async requestJson<T>(method: string, path: string, body?: unknown): Promise<T> {
    const response = await this.send(
      method,
      path,
      body === undefined ? undefined : JSON.stringify(body),
      body === undefined ? {} : { 'Content-Type': 'application/json' },
    );
    const text = await response.text();
    return (text ? JSON.parse(text) : undefined) as T;
  }

  private async send(method: string, path: string, body?: BodyInit, headers: Headers = {}) {
    const response = await fetch(`${config.apiUrl}/api${path}`, {
      method,
      body,
      headers: { ...headers, ...(await this.authHeaders()) },
    });
    if (!response.ok) throw new ApiError(response.status, await readProblem(response));
    return response;
  }
}

const messagesByStatus: Record<number, string> = {
  403: "Your role doesn't allow this.",
  404: 'This no longer exists.',
  429: 'Too many requests. Wait a minute and try again.',
};

/** The API explains what went wrong in the "detail" field of a problem details document. */
async function readProblem(response: Response): Promise<string> {
  const fallback = messagesByStatus[response.status] ?? 'Something went wrong. Try again later.';
  try {
    const problem = (await response.json()) as { detail?: string };
    return problem.detail ?? fallback;
  } catch {
    return fallback;
  }
}

function saveFile(content: Blob, fileName: string) {
  const url = URL.createObjectURL(content);
  const link = document.createElement('a');
  link.href = url;
  link.download = fileName;
  link.click();
  URL.revokeObjectURL(url);
}
