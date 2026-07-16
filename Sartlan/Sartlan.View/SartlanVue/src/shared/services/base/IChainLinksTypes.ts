import { ChainLinkStatus } from '@/shared/types'

export interface IChainLinkCreateRequest {
	projectId: number;
	orderIndex: number;
	original?: string;
	translate?: string;
	status?: ChainLinkStatus;
}
