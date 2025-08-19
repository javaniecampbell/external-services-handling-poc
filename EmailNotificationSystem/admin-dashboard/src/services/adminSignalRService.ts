import { HubConnection, HubConnectionBuilder, LogLevel } from '@microsoft/signalr';
import { toast } from 'react-toastify';

export interface EmailStatsNotification {
  totalEmails: number;
  completed: number;
  failed: number;
  processing: number;
  successRate: number;
  timestamp: string;
}

export interface EmailStatusNotification {
  emailId: string;
  status: string;
  details?: string;
  timestamp: string;
  applicationId?: string;
}

export interface ApplicationCreatedNotification {
  applicationId: string;
  applicantName: string;
  applicationType: string;
  timestamp: string;
}

export interface SystemAlertNotification {
  message: string;
  level: string;
  timestamp: string;
}

class AdminSignalRService {
  private connection: HubConnection | null = null;
  private isConnected = false;
  private eventHandlers: Map<string, Function[]> = new Map();

  constructor() {
    this.initializeConnection();
  }

  private initializeConnection() {
    const hubUrl = process.env.REACT_APP_SIGNALR_HUB_URL || 'http://localhost:5000/emailHub';
    
    this.connection = new HubConnectionBuilder()
      .withUrl(hubUrl)
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Information)
      .build();

    this.setupEventHandlers();
  }

  private setupEventHandlers() {
    if (!this.connection) return;

    this.connection.onreconnecting(() => {
      console.log('Admin SignalR: Attempting to reconnect...');
      this.isConnected = false;
      toast.warning('Connection lost. Attempting to reconnect...', { autoClose: 3000 });
    });

    this.connection.onreconnected(() => {
      console.log('Admin SignalR: Reconnected successfully');
      this.isConnected = true;
      toast.success('Reconnected successfully!', { autoClose: 3000 });
      // Rejoin admin group after reconnection
      this.joinAdminGroup();
    });

    this.connection.onclose(() => {
      console.log('Admin SignalR: Connection closed');
      this.isConnected = false;
      toast.error('Connection lost', { autoClose: 5000 });
    });

    // Email status changes
    this.connection.on('EmailStatusChanged', (notification: EmailStatusNotification) => {
      this.handleEmailStatusChanged(notification);
      this.emitEvent('emailStatusChanged', notification);
    });

    // Email statistics updates
    this.connection.on('EmailStatsUpdated', (stats: EmailStatsNotification) => {
      this.emitEvent('emailStatsUpdated', stats);
    });

    // New applications
    this.connection.on('ApplicationCreated', (notification: ApplicationCreatedNotification) => {
      this.handleApplicationCreated(notification);
      this.emitEvent('applicationCreated', notification);
    });

    // System alerts
    this.connection.on('SystemAlert', (alert: SystemAlertNotification) => {
      this.handleSystemAlert(alert);
      this.emitEvent('systemAlert', alert);
    });
  }

  public async startConnection(): Promise<void> {
    if (!this.connection) return;

    try {
      await this.connection.start();
      this.isConnected = true;
      console.log('Admin SignalR: Connected successfully');
      await this.joinAdminGroup();
    } catch (error) {
      console.error('Admin SignalR: Failed to connect', error);
      this.isConnected = false;
    }
  }

  public async stopConnection(): Promise<void> {
    if (!this.connection) return;

    try {
      await this.leaveAdminGroup();
      await this.connection.stop();
      this.isConnected = false;
      console.log('Admin SignalR: Disconnected successfully');
    } catch (error) {
      console.error('Admin SignalR: Failed to disconnect', error);
    }
  }

  public async joinAdminGroup(): Promise<void> {
    if (!this.connection || !this.isConnected) return;

    try {
      await this.connection.invoke('JoinAdminGroup');
      console.log('Admin SignalR: Joined admin group');
    } catch (error) {
      console.error('Admin SignalR: Failed to join admin group', error);
    }
  }

  public async leaveAdminGroup(): Promise<void> {
    if (!this.connection || !this.isConnected) return;

    try {
      await this.connection.invoke('LeaveAdminGroup');
      console.log('Admin SignalR: Left admin group');
    } catch (error) {
      console.error('Admin SignalR: Failed to leave admin group', error);
    }
  }

  // Event emitter pattern for React components
  public on(event: string, handler: Function): void {
    if (!this.eventHandlers.has(event)) {
      this.eventHandlers.set(event, []);
    }
    this.eventHandlers.get(event)!.push(handler);
  }

  public off(event: string, handler: Function): void {
    const handlers = this.eventHandlers.get(event);
    if (handlers) {
      const index = handlers.indexOf(handler);
      if (index > -1) {
        handlers.splice(index, 1);
      }
    }
  }

  private emitEvent(event: string, data: any): void {
    const handlers = this.eventHandlers.get(event);
    if (handlers) {
      handlers.forEach(handler => handler(data));
    }
  }

  private handleEmailStatusChanged(notification: EmailStatusNotification) {
    const statusEmoji = this.getStatusEmoji(notification.status);
    
    switch (notification.status.toLowerCase()) {
      case 'completed':
        toast.success(`${statusEmoji} Email delivered successfully`, {
          position: 'bottom-right',
          autoClose: 4000,
        });
        break;
      case 'failed':
        toast.error(`${statusEmoji} Email delivery failed`, {
          position: 'bottom-right',
          autoClose: 6000,
        });
        break;
    }
  }

  private handleApplicationCreated(notification: ApplicationCreatedNotification) {
    toast.info(`📝 New application: ${notification.applicationType} from ${notification.applicantName}`, {
      position: 'bottom-right',
      autoClose: 5000,
    });
  }

  private handleSystemAlert(alert: SystemAlertNotification) {
    const toastType = alert.level === 'error' ? toast.error : 
                     alert.level === 'warning' ? toast.warning : 
                     toast.info;
    
    toastType(`🔔 ${alert.message}`, {
      position: 'bottom-right',
      autoClose: 7000,
    });
  }

  private getStatusEmoji(status: string): string {
    switch (status.toLowerCase()) {
      case 'initiated': return '📝';
      case 'created': return '✏️';
      case 'processing': return '⏳';
      case 'completed': return '✅';
      case 'failed': return '❌';
      default: return '📧';
    }
  }

  public getConnectionState(): string {
    return this.connection?.state || 'Disconnected';
  }

  public isConnectionActive(): boolean {
    return this.isConnected;
  }
}

export const adminSignalRService = new AdminSignalRService();
