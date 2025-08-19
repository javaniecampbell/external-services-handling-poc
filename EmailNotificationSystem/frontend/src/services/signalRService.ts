import { HubConnection, HubConnectionBuilder, LogLevel } from '@microsoft/signalr';
import { toast } from 'react-toastify';

export interface EmailStatusNotification {
  emailId: string;
  status: string;
  details?: string;
  timestamp: string;
  applicationId?: string;
}

export interface ApplicationEmailNotification {
  emailId: string;
  status: string;
  details?: string;
  timestamp: string;
  applicationId: string;
}

class SignalRService {
  private connection: HubConnection | null = null;
  private isConnected = false;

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
      console.log('SignalR: Attempting to reconnect...');
      this.isConnected = false;
    });

    this.connection.onreconnected(() => {
      console.log('SignalR: Reconnected successfully');
      this.isConnected = true;
    });

    this.connection.onclose(() => {
      console.log('SignalR: Connection closed');
      this.isConnected = false;
    });

    // Handle application-specific email status updates
    this.connection.on('ApplicationEmailStatusChanged', (notification: ApplicationEmailNotification) => {
      this.handleApplicationEmailStatusChanged(notification);
    });
  }

  public async startConnection(): Promise<void> {
    if (!this.connection) return;

    try {
      await this.connection.start();
      this.isConnected = true;
      console.log('SignalR: Connected successfully');
    } catch (error) {
      console.error('SignalR: Failed to connect', error);
      this.isConnected = false;
    }
  }

  public async stopConnection(): Promise<void> {
    if (!this.connection) return;

    try {
      await this.connection.stop();
      this.isConnected = false;
      console.log('SignalR: Disconnected successfully');
    } catch (error) {
      console.error('SignalR: Failed to disconnect', error);
    }
  }

  public async joinApplicationGroup(applicationId: string): Promise<void> {
    if (!this.connection || !this.isConnected) return;

    try {
      await this.connection.invoke('JoinApplicationGroup', applicationId);
      console.log(`SignalR: Joined application group ${applicationId}`);
    } catch (error) {
      console.error('SignalR: Failed to join application group', error);
    }
  }

  public async leaveApplicationGroup(applicationId: string): Promise<void> {
    if (!this.connection || !this.isConnected) return;

    try {
      await this.connection.invoke('LeaveApplicationGroup', applicationId);
      console.log(`SignalR: Left application group ${applicationId}`);
    } catch (error) {
      console.error('SignalR: Failed to leave application group', error);
    }
  }

  private handleApplicationEmailStatusChanged(notification: ApplicationEmailNotification) {
    const statusEmoji = this.getStatusEmoji(notification.status);
    
    switch (notification.status.toLowerCase()) {
      case 'processing':
        toast.info(`${statusEmoji} Your email is being processed...`, {
          position: 'top-right',
          autoClose: 3000,
        });
        break;
      case 'completed':
        toast.success(`${statusEmoji} Confirmation email sent successfully!`, {
          position: 'top-right',
          autoClose: 5000,
        });
        break;
      case 'failed':
        toast.error(`${statusEmoji} Email delivery failed. We'll retry shortly.`, {
          position: 'top-right',
          autoClose: 7000,
        });
        break;
    }

    // Dispatch custom event for components to listen to
    window.dispatchEvent(new CustomEvent('emailStatusChanged', {
      detail: notification
    }));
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

export const signalRService = new SignalRService();
