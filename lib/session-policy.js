// DSH 0.3 resolves the session at the gateway. Never retry a rejected
// permission change through another service, or send the task on failure.
export async function configurePetSession(sessionId, invoke, commands, presets) {
  const preset = "workspace-write";
  if (!presets && commands?.execute?.length === 3) {
    // DSH 0.2 only. In 0.3 execute takes an Agent and an attachments array.
    const result = await commands.execute(sessionId, "/permission " + preset, AbortSignal.timeout(30000));
    if (result?.kind === "success") return;
  } else {
    const result = await invoke("permissionPresets", "set", { sessionId, preset }, AbortSignal.timeout(30000));
    if (result?.currentValue === preset) return;
  }
  throw new Error("新会话未确认 workspace-write 权限，任务尚未发送。");
}
