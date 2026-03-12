export function openPlaid(linkToken, dotNetRef) {
  if (!window.Plaid) {
    throw new Error('Plaid Link runtime not found. Ensure link-initialize.js is loaded.');
  }

  const handler = window.Plaid.create({
    token: linkToken,
    onSuccess: (publicToken, metadata) => {
      dotNetRef.invokeMethodAsync('OnPlaidSuccess', publicToken, metadata?.institution?.name ?? null);
    },
    onExit: (error) => {
      const errorCode = error?.error_code ?? null;
      const errorMessage = error?.error_message ?? null;
      dotNetRef.invokeMethodAsync('OnPlaidExit', errorCode, errorMessage);
    }
  });

  handler.open();
}
