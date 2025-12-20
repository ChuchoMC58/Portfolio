import { Component, ChangeDetectionStrategy, signal, effect, inject } from '@angular/core';
import { KnowledgeService } from '../services/knowledge.service';

// Web Speech API types
interface SpeechRecognitionEvent extends Event {
  results: SpeechRecognitionResultList;
  resultIndex: number;
}

interface SpeechRecognitionErrorEvent extends Event {
  error: string;
}

interface SpeechRecognition extends EventTarget {
  continuous: boolean;
  interimResults: boolean;
  lang: string;
  start(): void;
  stop(): void;
  abort(): void;
}

declare global {
  interface Window {
    SpeechRecognition: new () => SpeechRecognition;
    webkitSpeechRecognition: new () => SpeechRecognition;
  }
}

@Component({
  selector: 'app-voice-assistant',
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './voice-assistant.component.html',
  styleUrl: './voice-assistant.component.css'
})
export class VoiceAssistantComponent {
  private knowledgeService = inject(KnowledgeService);

  isListening = signal(false);
  waveformPath = signal('M 0 20 L 200 50');
  transcript = signal('');
  aiResponse = signal('');
  errorMessage = signal('');
  isSupported = signal(false);
  isProcessing = signal(false);

  private animationFrame: number | null = null;
  private wavePhase = 0;
  private recognition: SpeechRecognition | null = null;
  private finalTranscriptBuffer = '';
  private queryTimeout: any = null;

  constructor() {
    this.initializeSpeechRecognition();

    effect(() => {
      if (this.isListening()) {
        this.startWaveAnimation();
        this.startSpeechRecognition();
      } else {
        this.stopWaveAnimation();
        this.waveformPath.set('M 0 50 L 200 50');
        this.stopSpeechRecognition();
      }
    });
  }

  private initializeSpeechRecognition(): void {
    const SpeechRecognitionAPI = window.SpeechRecognition || window.webkitSpeechRecognition;

    if (!SpeechRecognitionAPI) {
      this.isSupported.set(false);
      this.errorMessage.set('Speech recognition not supported in this browser');
      return;
    }

    this.isSupported.set(true);
    this.recognition = new SpeechRecognitionAPI();
    this.recognition.continuous = true;
    this.recognition.interimResults = true;
    this.recognition.lang = 'en-US';

    this.recognition.addEventListener('result', (event: Event) => {
      const speechEvent = event as SpeechRecognitionEvent;
      let interimTranscript = '';
      let finalTranscript = '';

      for (let i = speechEvent.resultIndex; i < speechEvent.results.length; i++) {
        const transcript = speechEvent.results[i][0].transcript;
        if (speechEvent.results[i].isFinal) {
          finalTranscript += transcript + ' ';
        } else {
          interimTranscript += transcript;
        }
      }

      // If we have a final transcript, wait 3 seconds before querying
      if (finalTranscript) {
        // Clear previous timeout
        if (this.queryTimeout) {
          clearTimeout(this.queryTimeout);
        }

        // Accumulate the transcript (keep adding to it)
        this.finalTranscriptBuffer += ' ' + finalTranscript.trim();

        // Show accumulated final text + any new interim text
        this.transcript.set((this.finalTranscriptBuffer + ' ' + interimTranscript).trim());

        // Wait 2 seconds of silence before querying
        this.queryTimeout = setTimeout(() => {
          this.queryKnowledgeBase(this.finalTranscriptBuffer.trim());
          // Clear the buffer after sending the query so next question starts fresh
          this.finalTranscriptBuffer = '';
          this.queryTimeout = null;
        }, 2000);
      } else if (interimTranscript) {
        // Show accumulated final text + current interim text
        this.transcript.set((this.finalTranscriptBuffer + ' ' + interimTranscript).trim());
      }
    });

    this.recognition.addEventListener('error', (event: Event) => {
      const errorEvent = event as SpeechRecognitionErrorEvent;

      // Ignore common errors, just stop listening silently
      if (errorEvent.error === 'no-speech' || errorEvent.error === 'network') {
        this.isListening.set(false);
        return;
      }

      // Show other errors (like permission denied)
      this.errorMessage.set(`Error: ${errorEvent.error}`);
      this.isListening.set(false);
    });

    this.recognition.addEventListener('end', () => {
      if (this.isListening()) {
        // Restart if still in listening mode
        this.recognition?.start();
      }
    });
  }

  toggleListening(): void {
    if (!this.isSupported()) {
      return;
    }
    this.isListening.update(listening => !listening);
    this.errorMessage.set('');
  }

  private startSpeechRecognition(): void {
    if (this.recognition && this.isSupported()) {
      this.transcript.set('');
      this.aiResponse.set('');
      this.finalTranscriptBuffer = '';
      this.recognition.start();
    }
  }

  private queryKnowledgeBase(query: string): void {
    if (!query || this.isProcessing()) {
      return;
    }

    this.isProcessing.set(true);
    this.aiResponse.set('Thinking...');

    this.knowledgeService.queryKnowledge(query, 10).subscribe({
      next: (response) => {
        // RAG service now handles all the formatting and context selection
        const answer = response.answer || 'I don\'t have information about that. Please ask about my skills, projects, or experience.';
        this.aiResponse.set(answer);
        this.isProcessing.set(false);
      },
      error: (error) => {
        console.error('Error querying knowledge base:', error);
        this.aiResponse.set('Sorry, I encountered an error. Please make sure the backend API is running.');
        this.isProcessing.set(false);
      }
    });
  }

  private formatResponse(matches: any[]): string {
    if (matches.length === 0) {
      return 'I don\'t have information about that.';
    }

    // Always filter out page-info category
    const contentMatches = matches.filter(m => m.category !== 'page-info');

    // If no content after filtering, something is wrong
    if (contentMatches.length === 0) {
      return 'I don\'t have specific information about that. Please ask about my skills, projects, or experience.';
    }

    // Filter for skills - if ANY skill entries present, show all of them
    const skillMatches = contentMatches.filter(m => m.category === 'skill');
    if (skillMatches.length >= 1) {
      return skillMatches.map(m => m.content).join('\n\n');
    }

    // Filter for projects - if ANY project entries present, show all of them
    const projectMatches = contentMatches.filter(m => m.category === 'project');
    if (projectMatches.length >= 1) {
      return projectMatches.map(m => m.content).join('\n\n');
    }

    // Otherwise, return just the best match from filtered results
    return contentMatches[0].content;
  }

  private stopSpeechRecognition(): void {
    if (this.recognition) {
      this.recognition.stop();
    }
    // Clear any pending query timeout
    if (this.queryTimeout) {
      clearTimeout(this.queryTimeout);
      this.queryTimeout = null;
    }
  }

  private startWaveAnimation(): void {
    const animate = () => {
      this.wavePhase += 0.1;
      const path = this.generateWaveformPath();
      this.waveformPath.set(path);
      this.animationFrame = requestAnimationFrame(animate);
    };
    animate();
  }

  private stopWaveAnimation(): void {
    if (this.animationFrame !== null) {
      cancelAnimationFrame(this.animationFrame);
      this.animationFrame = null;
    }
    this.wavePhase = 0;
  }

  private generateWaveformPath(): string {
    const points: string[] = [];
    const width = 200;
    const height = 100;
    const centerY = height / 2;
    const segments = 50;

    for (let i = 0; i <= segments; i++) {
      const x = (i / segments) * width;
      const frequency = 0.05;
      const amplitude = 15 + Math.random() * 10;

      const y = centerY +
        Math.sin(x * frequency + this.wavePhase) * amplitude +
        Math.sin(x * frequency * 2 + this.wavePhase * 1.5) * (amplitude * 0.5) +
        Math.sin(x * frequency * 3 + this.wavePhase * 2) * (amplitude * 0.3);

      points.push(`${i === 0 ? 'M' : 'L'} ${x} ${y}`);
    }

    return points.join(' ');
  }
}
