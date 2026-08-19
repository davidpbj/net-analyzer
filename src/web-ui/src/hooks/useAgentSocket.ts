import { useState, useEffect, useRef, useCallback } from 'react';
import type { SystemSnapshot } from '../types/telemetry';

interface UseAgentSocketReturn {
  snapshot: SystemSnapshot | null;
  connected: boolean;
  error: string | null;
  reconnectCount: number;
}

export function useAgentSocket(url?: string): UseAgentSocketReturn {
  const wsUrl = url || `ws://${window.location.host}/ws`;
  const [snapshot, setSnapshot] = useState<SystemSnapshot | null>(null);
  const [connected, setConnected] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [reconnectCount, setReconnectCount] = useState(0);
  const wsRef = useRef<WebSocket | null>(null);
  const reconnectTimerRef = useRef<number | null>(null);
  const mountedRef = useRef(true);

  const connect = useCallback(() => {
    if (!mountedRef.current) return;
    
    try {
      const ws = new WebSocket(wsUrl);
      wsRef.current = ws;

      ws.onopen = () => {
        if (!mountedRef.current) return;
        setConnected(true);
        setError(null);
        console.log('[NetAnalyzer] WebSocket connected');
      };

      ws.onmessage = (event) => {
        if (!mountedRef.current) return;
        try {
          const data: SystemSnapshot = JSON.parse(event.data);
          setSnapshot(data);
        } catch (e) {
          console.error('[NetAnalyzer] Failed to parse message:', e);
        }
      };

      ws.onclose = () => {
        if (!mountedRef.current) return;
        setConnected(false);
        wsRef.current = null;
        // Reconnect with exponential backoff (max 5s)
        const delay = Math.min(1000 * Math.pow(1.5, reconnectCount), 5000);
        console.log(`[NetAnalyzer] Disconnected. Reconnecting in ${Math.round(delay)}ms...`);
        reconnectTimerRef.current = window.setTimeout(() => {
          setReconnectCount(c => c + 1);
          connect();
        }, delay);
      };

      ws.onerror = () => {
        if (!mountedRef.current) return;
        setError('Connection failed');
      };
    } catch (e) {
      setError(`Failed to connect: ${e}`);
    }
  }, [wsUrl, reconnectCount]);

  useEffect(() => {
    mountedRef.current = true;
    connect();

    return () => {
      mountedRef.current = false;
      if (reconnectTimerRef.current) {
        clearTimeout(reconnectTimerRef.current);
      }
      if (wsRef.current) {
        wsRef.current.close();
      }
    };
  }, [connect]);

  return { snapshot, connected, error, reconnectCount };
}
